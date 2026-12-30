using System.Globalization;
using TipSimulator.Models;
using TipSimulator.Services;
namespace TipSimulator.Views;
public partial class TipDetailPage : ContentPage
{
    private readonly TipRecord record;
    public TipDetailPage(TipRecord record)
    {
        InitializeComponent(); this.record = record;
        var l = record.Location;
        Details.Text = $"{record.Summary}\n\n{record.Place}\n\nLocal: {record.TimestampLocal:O}\nUTC: {record.TimestampUtc:O}\n\nBill: {(record.BillAmount.HasValue ? $"${record.BillAmount:0.00}" : "Not configured")}\nType: {record.SelectionKind}\n\nLatitude: {l?.Latitude?.ToString(CultureInfo.InvariantCulture) ?? "—"}\nLongitude: {l?.Longitude?.ToString(CultureInfo.InvariantCulture) ?? "—"}\nAccuracy: {l?.AccuracyMeters?.ToString("0.0", CultureInfo.InvariantCulture) ?? "—"} m\nCity: {l?.City ?? "—"}\nState: {l?.State ?? "—"}\nState code: {l?.StateCode ?? "—"}\nCountry: {l?.Country ?? "—"}\n\nRecord ID: {record.Id}";
        MapButton.IsVisible = l?.Latitude is not null && l.Longitude is not null;
        if (record.PhotoFileName is { } fileName)
        {
            try
            {
                var path = new TipStorageService(FileSystem.AppDataDirectory).GetPhotoPath(fileName);
                if (File.Exists(path)) { TipPhoto.Source = ImageSource.FromFile(path); TipPhoto.IsVisible = true; }
            }
            catch (ArgumentException) { /* A malformed imported path must never escape private photo storage. */ }
        }
    }
    private async void OpenMap(object? sender, EventArgs e)
    {
        if (record.Location is not { Latitude: { } lat, Longitude: { } lon }) return;
        if (!await DisplayAlertAsync("Open external map?", "The map provider will receive these coordinates.", "Open map", "Cancel")) return;
        try { await Launcher.Default.OpenAsync($"https://www.openstreetmap.org/?mlat={lat.ToString(CultureInfo.InvariantCulture)}&mlon={lon.ToString(CultureInfo.InvariantCulture)}#map=16/{lat.ToString(CultureInfo.InvariantCulture)}/{lon.ToString(CultureInfo.InvariantCulture)}"); }
        catch (Exception ex) { await DisplayAlertAsync("Map unavailable", ex.Message, "OK"); }
    }
}
