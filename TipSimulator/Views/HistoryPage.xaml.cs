using TipSimulator.ViewModels;
using TipSimulator.Models;
namespace TipSimulator.Views;
public partial class HistoryPage : ContentPage
{
    private readonly HistoryViewModel vm;
    public HistoryPage(HistoryViewModel vm) { InitializeComponent(); BindingContext = this.vm = vm; }
    protected override async void OnAppearing() { base.OnAppearing(); await vm.LoadAsync(); }
    private async void ClearLogClicked(object? sender, EventArgs e) => await vm.ClearAsync();
    private async void Selected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not TipRecord record) return;
        ((CollectionView)sender!).SelectedItem = null;
        await Navigation.PushAsync(new TipDetailPage(record));
    }
}
