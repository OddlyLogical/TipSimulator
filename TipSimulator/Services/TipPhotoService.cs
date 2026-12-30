namespace TipSimulator.Services;

public sealed class TipPhotoService(TipStorageService storage)
{
    public async Task CaptureAsync(Guid tipId)
    {
        if (!MediaPicker.Default.IsCaptureSupported) throw new FeatureNotSupportedException("No camera app is available on this device.");
        if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            throw new PermissionException("Camera access was not granted. You can enable it in Android app settings if you want to take a photo later.");

        var photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions { Title = "A picture for fun" });
        if (photo is null) return; // The person can cancel the camera without changing their saved tip.
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif" }.Contains(extension))
            throw new InvalidDataException("The camera returned an unsupported image format.");
        var fileName = tipId.ToString("N") + extension;
        var destination = storage.GetPhotoPath(fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temporary = destination + ".tmp";
        var attached = false;
        try
        {
            await using (var input = await photo.OpenReadAsync())
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
                await input.CopyToAsync(output);
            File.Move(temporary, destination);
            await storage.AttachPhotoAsync(tipId, fileName);
            attached = true;
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
            if (!attached && File.Exists(destination)) File.Delete(destination);
        }
    }
}
