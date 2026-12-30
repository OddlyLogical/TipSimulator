using TipSimulator.Models;
using TipSimulator.Services;
using System.Text.Json;

var passed = 0;
void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL: " + name); Console.WriteLine("PASS: " + name); passed++; }
Check(TipCalculationService.Percentage(40, 15) == 6, "15% of $40");
Check(TipCalculationService.Percentage(40, 20) == 8 && TipCalculationService.Percentage(40, 25) == 10, "20% and 25%");
Check(TipCalculationService.Percentage(null, 15) is null, "No bill means unknown money");
Check(TipCalculationService.Percentage(null, 0) == 0, "No tip records zero without a bill");
Check(TipCalculationService.Percentage(1, 12.5m) == .13m, "Midpoint rounds away from zero");
Check(TipCalculationService.Custom(1.235m) == 1.24m, "Custom dollars rounded");
Check(TipCalculationService.Percentage(40, 37.5m) == 15, "Custom percentage");
try { TipCalculationService.Custom(-1); throw new Exception("Negative value accepted"); } catch (ArgumentOutOfRangeException) { Check(true, "Negative amount rejected"); }
var dir = Path.Combine(Path.GetTempPath(), "TipSimulator-tests-" + Guid.NewGuid());
Directory.CreateDirectory(dir);
try
{
    var storage = new TipStorageService(dir);
    Check((await storage.ReadAsync()).Count == 0, "Missing history");
    var now = DateTimeOffset.Now;
    var first = new TipRecord { TimestampLocal = now, TimestampUtc = now.ToUniversalTime(), BillAmount = 40, TipPercentage = 25, TipAmount = 10, Location = new(27.64, -80.4, 12, "Vero Beach", "Florida", "FL", "US") };
    await storage.AddAsync(first);
    var roundtrip = (await new TipStorageService(dir).ReadAsync()).Single();
    Check(roundtrip.Id == first.Id && roundtrip.Location == first.Location && roundtrip.TimestampLocal == first.TimestampLocal, "JSON round trip across service restart");
    Check(roundtrip.PhotoFileName is null, "Existing tips remain compatible without a photo");
    var photoName = first.Id.ToString("N") + ".jpg";
    var photoPath = storage.GetPhotoPath(photoName);
    Directory.CreateDirectory(Path.GetDirectoryName(photoPath)!);
    await File.WriteAllBytesAsync(photoPath, [1, 2, 3]);
    await storage.AttachPhotoAsync(first.Id, photoName);
    Check((await new TipStorageService(dir).ReadAsync()).Single().PhotoFileName == photoName, "Photo link survives restart");
    try { storage.GetPhotoPath("../outside.jpg"); throw new Exception("Unsafe photo path accepted"); }
    catch (ArgumentException) { Check(true, "Photo paths cannot escape app storage"); }
    try { await storage.AttachPhotoAsync(first.Id, Guid.NewGuid().ToString("N") + ".jpg"); throw new Exception("Wrong photo owner accepted"); }
    catch (ArgumentException) { Check(true, "Photo must belong to its tip"); }
    var absentId = Guid.NewGuid();
    try { await storage.AttachPhotoAsync(absentId, absentId.ToString("N") + ".jpg"); throw new Exception("Missing tip accepted"); }
    catch (InvalidOperationException) { Check((await storage.ReadAsync()).Count == 1, "Photo failure leaves the saved tip intact"); }
    await Task.WhenAll(Enumerable.Range(0, 50).Select(i => new TipStorageService(dir).AddAsync(new TipRecord { TipPercentage = 20, TipAmount = 8 })));
    Check((await storage.ReadAsync()).Count == 51, "Concurrent append from 50 service instances");
    using var doc = JsonDocument.Parse(await storage.ExportAsync());
    Check(doc.RootElement.GetProperty("schemaVersion").GetInt32() == 1 && doc.RootElement.GetProperty("tips").GetArrayLength() == 51, "Export schema and multiple records");
    await storage.ClearAsync();
    Check((await new TipStorageService(dir).ReadAsync()).Count == 0, "Clear log persists across restart");
    Check(!File.Exists(photoPath), "Clear log removes associated photo files");
    await File.WriteAllTextAsync(Path.Combine(dir, "tips.json"), "{broken");
    await storage.AddAsync(first);
    Check((await storage.ReadAsync()).Count == 1 && Directory.GetFiles(dir, "*.corrupt-*.json").Length == 1 && storage.RecoveryNotice is not null, "Corruption preserved before recovery");
    Check(await File.ReadAllTextAsync(Directory.GetFiles(dir, "*.corrupt-*.json").Single()) == "{broken", "Corrupt bytes preserved exactly");
    await File.WriteAllTextAsync(Path.Combine(dir, "tips.json"), "{\"schemaVersion\":2,\"tips\":[]}");
    try { await storage.AddAsync(first); throw new Exception("Unknown schema accepted"); } catch (InvalidDataException) { Check((await File.ReadAllTextAsync(Path.Combine(dir, "tips.json"))).Contains(":2"), "Unknown schema never overwritten"); }
    var settings = new SettingsService(dir);
    Check(!(await settings.ReadAsync()).RecordLocation, "Location defaults off");
    await settings.SaveAsync(new AppSettings { BillAmount = 40, RecordLocation = true });
    Check((await new SettingsService(dir).ReadAsync()).BillAmount == 40, "Settings survive restart");
}
finally { Directory.Delete(dir, true); }
var calls = 0;
var disabled = new LocationService(new StubProvider(_ => { calls++; return Task.FromResult<TipLocation?>(null); }));
Check(await disabled.CaptureAsync(false) is null && calls == 0, "Location off never invokes provider");
Check(await new LocationService(new StubProvider(_ => throw new UnauthorizedAccessException())).CaptureAsync(true) is null, "Permission denied fallback");
Check(await new LocationService(new StubProvider(async token => { await Task.Delay(1000, token); return null; })).CaptureAsync(true, TimeSpan.FromMilliseconds(10)) is null, "GPS timeout fallback");
Check(await new LocationService(new StubProvider(_ => throw new IOException())).CaptureAsync(true) is null, "GPS unavailable fallback");
var partial = new TipLocation(1, 2);
Check(await new LocationService(new StubProvider(_ => Task.FromResult<TipLocation?>(partial))).CaptureAsync(true) == partial, "Missing city/state preserves coordinates");
Check(UsStates.Normalize("fl", "US") == ("Florida", "FL") && UsStates.Normalize("Florida", "US") == ("Florida", "FL"), "US state normalization");
Check(UsStates.Normalize("Ontario", "CA") == ("Ontario", null), "Foreign state stays intact");
var stats = StatisticsService.Calculate([
    new() { TipPercentage = 25, TipAmount = 10, Location = new(City: "Vero Beach", State: "Florida", Country: "US") },
    new() { TipPercentage = 15, TipAmount = 6, Location = new(City: "Vero Beach", State: "Florida", Country: "US") },
    new() { TipPercentage = 0, TipAmount = 0 }, new() { TipAmount = 5, SelectionKind = "customAmount" }
]);
Check(stats.Count == 4 && stats.Total == 21 && stats.Largest == 10 && stats.Average == 40m / 3 && stats.ZeroTips == 1, "Aggregate statistics and custom dollar exclusion");
Check(stats.Cities == 1 && stats.States == 1 && stats.City?.Count == 2 && stats.City.Average == 20, "Location rankings include sample counts");
var empty = StatisticsService.Calculate([]);
Check(empty.Count == 0 && empty.Average is null && empty.City is null && empty.Largest is null, "Empty dashboard");
Console.WriteLine($"All {passed} checks passed.");

sealed class StubProvider(Func<CancellationToken, Task<TipLocation?>> handler) : ILocationProvider
{ public Task<TipLocation?> GetAsync(CancellationToken token) => handler(token); }
