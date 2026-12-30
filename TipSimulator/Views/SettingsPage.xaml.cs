using TipSimulator.ViewModels;
namespace TipSimulator.Views;
public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel vm;
    public SettingsPage(SettingsViewModel vm) { InitializeComponent(); BindingContext = this.vm = vm; }
    protected override async void OnAppearing() { base.OnAppearing(); await vm.LoadAsync(); }
}
