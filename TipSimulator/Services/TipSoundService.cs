using Android.Media;

namespace TipSimulator.Services;

public sealed class TipSoundService
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private MediaPlayer? player;
    private string? cachedPath;

    public async Task PlayAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (cachedPath is null || !File.Exists(cachedPath))
            {
                var path = Path.Combine(FileSystem.CacheDirectory, "payment_confirmation.mp3");
                await using (var input = await FileSystem.OpenAppPackageFileAsync("payment_confirmation.mp3"))
                await using (var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
                    await input.CopyToAsync(output);
                cachedPath = path;
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (player is { } previous) Release(previous);
                var current = new MediaPlayer();
                player = current;
                try
                {
                    current.SetAudioAttributes(new AudioAttributes.Builder()
                        .SetUsage(AudioUsageKind.Media)!
                        .SetContentType(AudioContentType.Sonification)!
                        .Build());
                    current.Prepared += (_, _) => { if (ReferenceEquals(player, current)) current.Start(); };
                    current.Completion += (_, _) => Release(current);
                    current.Error += (_, args) => { args.Handled = true; Release(current); };
                    current.SetDataSource(cachedPath);
                    current.PrepareAsync();
                }
                catch { Release(current); throw; }
            });
        }
        catch (Exception ex)
        {
            // A playback problem must not undo a saved tip or prevent the photo prompt.
            System.Diagnostics.Debug.WriteLine($"Confirmation sound unavailable: {ex.Message}");
        }
        finally { gate.Release(); }
    }

    private void Release(MediaPlayer current)
    {
        if (!ReferenceEquals(player, current)) return;
        player = null;
        current.Release();
        current.Dispose();
    }
}
