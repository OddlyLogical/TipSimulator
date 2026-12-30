using TipSimulator.Models;
using TipSimulator.Services;
namespace TipSimulator.ViewModels;

public sealed class SettingsViewModel(SettingsService settings, TipStorageService storage) : BaseViewModel
{
    public string Bill { get; set; } = "";
    public string Percentages { get; set; } = "15, 20, 25";
    public string Delay { get; set; } = "3";
    public bool Haptics { get; set; } = true;
    public bool Sound { get; set; }
    public bool Location { get; set; }
    public AsyncCommand SaveCommand => new(() => Guard(async () => {
        decimal? bill = null;
        if (!string.IsNullOrWhiteSpace(Bill)) { if (!decimal.TryParse(Bill, out var b) || b < 0 || b > 1000000) throw new ArgumentException("Bill must be blank or between $0 and $1,000,000."); bill = TipCalculationService.Round(b); }
        var parts = Percentages.Split(',');
        if (parts.Length != 3 || parts.Any(p => !decimal.TryParse(p.Trim(), out var n) || n < 0 || n > 10000)) throw new ArgumentException("Enter exactly three percentages, separated by commas (0–10,000).");
        if (!int.TryParse(Delay, out var delay) || delay < 1 || delay > 15) throw new ArgumentException("Confirmation delay must be 1–15 seconds.");
        var old = await settings.ReadAsync();
        if (Location && !old.RecordLocation && !await Page.DisplayAlertAsync("Record location with tips?", "Only when you explicitly record a tip, Android will be asked for location permission. Coordinates, accuracy, city, state and country are saved locally. Reverse geocoding may use your device's online geocoding provider. No identity or background location is collected.", "Enable", "Cancel")) { Location = false; Changed(nameof(Location)); }
        await settings.SaveAsync(new AppSettings { BillAmount = bill, Percentages = parts.Select(p => decimal.Parse(p.Trim())).ToArray(), Haptics = Haptics, Sound = Sound, ConfirmationSeconds = delay, RecordLocation = Location });
        Status = "Settings saved.";
    }));
    public AsyncCommand ExportCommand => new(() => Guard(async () => {
        var path = Path.Combine(FileSystem.CacheDirectory, "tips.json");
        await File.WriteAllTextAsync(path, await storage.ExportAsync());
        await Share.Default.RequestAsync(new ShareFileRequest { Title = "Export simulated tips (may include location)", File = new ShareFile(path, "application/json") });
    }));
    public AsyncCommand ClearCommand => new(() => Guard(async () => {
        if (await Page.DisplayAlertAsync("Clear all history?", "This permanently deletes the active tip history and its in-app photos on this device. JSON exports contain records, not photo files.", "Clear history", "Cancel")) { await storage.ClearAsync(); Status = "History cleared."; }
    }));
    public Task LoadAsync() => Guard(async () => {
        var s = await settings.ReadAsync(); Bill = s.BillAmount?.ToString("0.00") ?? ""; Percentages = string.Join(", ", s.Percentages ?? [15,20,25]); Delay = s.ConfirmationSeconds.ToString(); Haptics = s.Haptics; Sound = s.Sound; Location = s.RecordLocation;
        foreach (var p in new[] { nameof(Bill), nameof(Percentages), nameof(Delay), nameof(Haptics), nameof(Sound), nameof(Location) }) Changed(p);
    });
}
