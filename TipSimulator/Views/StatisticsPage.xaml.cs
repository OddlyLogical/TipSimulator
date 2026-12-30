using TipSimulator.ViewModels;
namespace TipSimulator.Views;
public partial class StatisticsPage : ContentPage
{
    private readonly StatisticsViewModel vm;
    public StatisticsPage(StatisticsViewModel vm) { InitializeComponent(); BindingContext = this.vm = vm; }
    protected override async void OnAppearing() { base.OnAppearing(); Opacity = 0; await vm.LoadAsync(); await this.FadeToAsync(1, 200); }
}
