using TipSimulator.Models;
using TipSimulator.Services;
namespace TipSimulator.ViewModels;

public sealed class TipViewModel(TipStorageService storage, SettingsService settings, LocationService location, TipPhotoService photos, TipSoundService sound) : BaseViewModel
{
    private AppSettings preferences = new();
    private bool showingToast;
    private int toastVersion;
    public bool ShowingToast { get => showingToast; private set => Set(ref showingToast, value); }
    private async Task ShowToastAsync()
    {
        var version = ++toastVersion;
        ShowingToast = true;
        await Task.Delay(TimeSpan.FromSeconds(3));
        if (version == toastVersion) ShowingToast = false;
    }
    public string BillLabel => preferences.BillAmount is { } b ? $"${b:0.00}" : "TIP SIMULATOR";
    public string First => Choice(0);
    public string Second => Choice(1);
    public string Third => Choice(2);
    public bool CanEnableLocation => !preferences.RecordLocation;
    public Task EnableLocationAsync() => Guard(async () => {
        if (!await Page.DisplayAlertAsync("Enable GPS for tips?", "Your location will be requested only when you record a tip. Coordinates and available city/state are saved on this device. Android will ask permission on your next tip. Reverse geocoding may use the device’s online provider. No background tracking.", "Enable", "Cancel")) return;
        preferences = (await settings.ReadAsync()) with { RecordLocation = true };
        await settings.SaveAsync(preferences);
        Changed(nameof(LocationLabel));
        Changed(nameof(CanEnableLocation));
    });
    public string LocationLabel => preferences.RecordLocation ? "Location enabled · captured only when you tip" : "Location off · your records stay on this device";
    private string Choice(int i)
    {
        var p = preferences.Percentages[i]; var amount = TipCalculationService.Percentage(preferences.BillAmount, p);
        return $"{p:0.##}%" + (amount is { } a ? $"\n${a:0.00}" : "");
    }
    public async Task LoadAsync()
    {
        await Guard(async () => {
            preferences = await settings.ReadAsync();
            if (preferences.Percentages is not { Length: 3 } || preferences.Percentages.Any(p => p < 0 || p > 10000) || preferences.BillAmount < 0) preferences = new();
            foreach (var name in new[] { nameof(BillLabel), nameof(First), nameof(Second), nameof(Third), nameof(LocationLabel), nameof(CanEnableLocation) }) Changed(name);
        });
    }
    public Task SelectAsync(int i) => RecordAsync(preferences.Percentages[i], null, "percentage");
    public Task NoTipAsync() => RecordAsync(0, 0, "noTip");
    public async Task CustomAsync()
    {
        if (IsBusy) return;
        var mode = await Page.DisplayActionSheetAsync("Custom simulated tip", "Cancel", null, "Percentage", "Dollar amount");
        if (mode is not ("Percentage" or "Dollar amount")) return;
        var input = await Page.DisplayPromptAsync(mode, "Enter a non-negative value", "Record", "Cancel", keyboard: Keyboard.Numeric);
        if (input is null) return;
        if (!decimal.TryParse(input, out var value) || value < 0 || value > 1000000 || (mode == "Percentage" && value > 10000))
        { await Alert("Check the value", "Enter a valid positive amount (up to $1,000,000 or 10,000%)."); return; }
        await RecordAsync(mode == "Percentage" ? value : preferences.BillAmount > 0 ? TipCalculationService.Round(value / preferences.BillAmount.Value * 100) : null,
            mode == "Dollar amount" ? TipCalculationService.Custom(value) : null, mode == "Percentage" ? "customPercentage" : "customAmount");
    }
    private async Task RecordAsync(decimal? percentage, decimal? amount, string kind)
    {
        await Guard(async () => {
            if (preferences.Haptics) { try { HapticFeedback.Default.Perform(HapticFeedbackType.Click); } catch (Exception) { } }
            var now = DateTimeOffset.Now;
            var tip = new TipRecord { TimestampLocal = now, TimestampUtc = now.ToUniversalTime(), BillAmount = preferences.BillAmount,
                TipPercentage = percentage, TipAmount = amount ?? (percentage is { } p ? TipCalculationService.Percentage(preferences.BillAmount, p) : null),
                Location = await location.CaptureAsync(preferences.RecordLocation), SelectionKind = kind };
            await storage.AddAsync(tip);
            if (preferences.Sound) await sound.PlayAsync();
            await ShowToastAsync();
            if (await Page.DisplayAlertAsync("A picture for fun?", "Can the app take a picture for fun? It’s optional. If you agree, the camera opens and you choose when to take the picture. The photo stays on this device with this tip.", "Take picture", "No thanks"))
            {
                try { await photos.CaptureAsync(tip.Id); }
                catch (OperationCanceledException) { }
                catch (Exception ex) { await Alert("Photo unavailable", "Your tip is already saved. " + ex.Message); }
            }
        });
    }
}
