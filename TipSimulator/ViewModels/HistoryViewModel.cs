using System.Collections.ObjectModel;
using TipSimulator.Models;
using TipSimulator.Services;
namespace TipSimulator.ViewModels;

public sealed class HistoryViewModel(TipStorageService storage) : BaseViewModel
{
    private List<TipRecord> all = [];
    public Task ClearAsync() => Guard(async () => {
        if (!await Page.DisplayAlertAsync("Clear log?", "Delete all saved simulated tips and their in-app photos on this device? Export first if you want to keep a copy of the records. JSON exports do not include photo files.", "Clear log", "Cancel")) return;
        await storage.ClearAsync();
        all.Clear();
        Apply();
    });
    public ObservableCollection<TipRecord> Records { get; } = [];
    private string city = "", state = "";
    private int sort;
    private bool filterDate;
    private DateTime date = DateTime.Today;
    public string City { get => city; set { Set(ref city, value); Apply(); } }
    public string State { get => state; set { Set(ref state, value); Apply(); } }
    public int Sort { get => sort; set { Set(ref sort, value); Apply(); } }
    public bool FilterDate { get => filterDate; set { Set(ref filterDate, value); Apply(); } }
    public DateTime Date { get => date; set { Set(ref date, value); Apply(); } }
    public Task LoadAsync() => Guard(async () => { all = await storage.ReadAsync(); Apply(); if (storage.RecoveryNotice is { } n) await Alert("History recovery", n); });
    private void Apply()
    {
        var query = all.Where(t => (t.Location?.City ?? "").Contains(City ?? "", StringComparison.OrdinalIgnoreCase)
            && string.Join(" ", t.Location?.State, t.Location?.StateCode).Contains(State ?? "", StringComparison.OrdinalIgnoreCase)
            && (!FilterDate || t.TimestampLocal.Date == Date.Date));
        query = Sort switch { 1 => query.OrderBy(t => t.TimestampUtc), 2 => query.OrderByDescending(t => t.TipAmount.HasValue).ThenByDescending(t => t.TipAmount).ThenByDescending(t => t.TipPercentage), _ => query.OrderByDescending(t => t.TimestampUtc) };
        Records.Clear(); foreach (var t in query) Records.Add(t);
        Status = $"{Records.Count} simulated tips · tap a record for details";
    }
}
