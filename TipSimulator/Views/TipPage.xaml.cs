using TipSimulator.ViewModels;
using Microsoft.Extensions.DependencyInjection;
namespace TipSimulator.Views;
public partial class TipPage : ContentPage
{
    private readonly TipViewModel vm;
    private readonly IServiceProvider services;
    public TipPage(TipViewModel vm, IServiceProvider services) { InitializeComponent(); BindingContext = this.vm = vm; this.services = services; }
    protected override async void OnAppearing() { base.OnAppearing(); await vm.LoadAsync(); }
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width > 0 && height > 0) NavigationControls.IsVisible = height >= width;
    }
    private async Task Animate(object sender, Func<Task> action)
    {
        if (vm.IsBusy) return;
        await vm.Guard(async () => { var view = (VisualElement)sender; await view.ScaleToAsync(.95, 75); await view.ScaleToAsync(1, 100); });
        await action();
    }
    private async void FirstClicked(object? sender, EventArgs e) => await Animate(sender!, () => vm.SelectAsync(0));
    private async void SecondClicked(object? sender, EventArgs e) => await Animate(sender!, () => vm.SelectAsync(1));
    private async void ThirdClicked(object? sender, EventArgs e) => await Animate(sender!, () => vm.SelectAsync(2));
    private async void CustomClicked(object? sender, EventArgs e) => await Animate(sender!, vm.CustomAsync);
    private async void NoTipClicked(object? sender, EventArgs e) => await Animate(sender!, vm.NoTipAsync);
    private async void EnableLocationClicked(object? sender, EventArgs e) => await vm.EnableLocationAsync();
    private async void HistoryClicked(object? sender, EventArgs e) { if (!vm.IsBusy) await Navigation.PushAsync(services.GetRequiredService<HistoryPage>()); }
    private async void StatisticsClicked(object? sender, EventArgs e) { if (!vm.IsBusy) await Navigation.PushAsync(services.GetRequiredService<StatisticsPage>()); }
    private async void SettingsClicked(object? sender, EventArgs e) { if (!vm.IsBusy) await Navigation.PushAsync(services.GetRequiredService<SettingsPage>()); }
}
