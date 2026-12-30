using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using TipSimulator.Models;

namespace TipSimulator.Services;

public sealed class TipDocument
{
    public int SchemaVersion { get; set; } = 1;
    public List<TipRecord> Tips { get; set; } = [];
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(TipDocument))]
[JsonSerializable(typeof(AppSettings))]
internal partial class StorageJsonContext : JsonSerializerContext { }

// One gate per canonical path also protects separate service instances in this process.
public sealed class JsonFile<T> where T : class, new()
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.OrdinalIgnoreCase);
    private readonly string path;
    private readonly SemaphoreSlim gate;
    public string? RecoveryNotice { get; private set; }
    public static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    private static JsonTypeInfo<T> TypeInfo => (JsonTypeInfo<T>)(StorageJsonContext.Default.GetTypeInfo(typeof(T)) ?? throw new InvalidOperationException("Unknown JSON storage type"));
    public JsonFile(string path) { this.path = Path.GetFullPath(path); gate = Gates.GetOrAdd(this.path, _ => new(1, 1)); }
    public async Task<T> ReadAsync() { await gate.WaitAsync(); try { return await ReadInternal(); } finally { gate.Release(); } }
    private async Task<T> ReadInternal()
    {
        if (!File.Exists(path)) return new();
        try
        {
            await using var input = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync(input, TypeInfo) ?? throw new JsonException("Empty document");
        }
        catch (JsonException)
        {
            var backup = path + ".corrupt-" + Guid.NewGuid().ToString("N") + ".json";
            File.Copy(path, backup, false);
            RecoveryNotice = $"Unreadable JSON was preserved as {Path.GetFileName(backup)}. A new file will be created on the next save.";
            return new();
        }
    }
    public async Task<T> UpdateAsync(Func<T, T> update)
    {
        await gate.WaitAsync();
        try
        {
            var value = update(await ReadInternal());
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                { await JsonSerializer.SerializeAsync(output, value, TypeInfo); await output.FlushAsync(); output.Flush(true); }
                File.Move(temp, path, true); // same-directory atomic rename on Android
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            return value;
        }
        finally { gate.Release(); }
    }
}

public sealed class TipStorageService(string directory)
{
    private readonly JsonFile<TipDocument> file = new(Path.Combine(directory, "tips.json"));
    public string? RecoveryNotice => file.RecoveryNotice;
    private static TipDocument Validate(TipDocument d) => d.SchemaVersion != 1 || d.Tips is null || d.Tips.Any(t => t is null)
        ? throw new InvalidDataException("Unsupported history schema. The original file has been left untouched.") : d;
    public async Task<List<TipRecord>> ReadAsync() => Validate(await file.ReadAsync()).Tips;
    public async Task AddAsync(TipRecord record) => await file.UpdateAsync(d => { Validate(d).Tips.Add(record); return d; });
    public string GetPhotoPath(string fileName)
    {
        if (fileName.Contains('/') || fileName.Contains('\\') || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _)
            || !new[] { ".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif" }.Contains(Path.GetExtension(fileName).ToLowerInvariant()))
            throw new ArgumentException("Invalid photo file name.", nameof(fileName));
        return Path.Combine(directory, "photos", fileName);
    }
    public async Task AttachPhotoAsync(Guid tipId, string fileName)
    {
        _ = GetPhotoPath(fileName);
        if (Path.GetFileNameWithoutExtension(fileName) != tipId.ToString("N")) throw new ArgumentException("Photo must belong to this tip.");
        await file.UpdateAsync(d => {
            var tips = Validate(d).Tips;
            var index = tips.FindIndex(t => t.Id == tipId);
            if (index < 0) throw new InvalidOperationException("This tip is no longer in the log.");
            tips[index] = tips[index] with { PhotoFileName = fileName };
            return d;
        });
    }
    public async Task ClearAsync()
    {
        string[] photos = [];
        await file.UpdateAsync(d => {
            photos = Validate(d).Tips.Where(t => t.PhotoFileName is not null).Select(t => t.PhotoFileName!).ToArray();
            d.Tips.Clear();
            return d;
        });
        foreach (var photo in photos)
        {
            var path = GetPhotoPath(photo);
            if (File.Exists(path)) File.Delete(path);
        }
    }
    public async Task<string> ExportAsync() => JsonSerializer.Serialize(new TipDocument { Tips = await ReadAsync() }, StorageJsonContext.Default.TipDocument);
}

public sealed class SettingsService(string directory)
{
    private readonly JsonFile<AppSettings> file = new(Path.Combine(directory, "settings.json"));
    public Task<AppSettings> ReadAsync() => file.ReadAsync();
    public Task<AppSettings> SaveAsync(AppSettings settings) => file.UpdateAsync(_ => settings);
}
