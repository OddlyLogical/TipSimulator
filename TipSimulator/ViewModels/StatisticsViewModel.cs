using TipSimulator.Services;
namespace TipSimulator.ViewModels;

public sealed class StatisticsViewModel(TipStorageService storage) : BaseViewModel
{
    public string Dashboard { get; private set; } = "";
    public string Hall { get; private set; } = "";
    private static string Rank(Ranking? r) => r is null ? "No location samples yet" : $"{r.Name}\n{r.Average:0.##}% average · n = {r.Count}";
    public Task LoadAsync() => Guard(async () => {
        var s = StatisticsService.Calculate(await storage.ReadAsync());
        Dashboard = $"{s.Count} simulated tips\n\n${s.Total:0.00} imaginary money\n\nAverage tip: {Percent(s.Average)}\nLargest tip: {Money(s.Largest)}\nMost common percentage: {Percent(s.Common)}\n\n{s.Cities} cities · {s.States} states\n\nMOST GENEROUS CITY\n{Rank(s.City)}\n\nMOST GENEROUS STATE\n{Rank(s.State)}\n\nDollar-only tips without a bill are excluded from percentage averages. Unknown amounts are excluded from money totals. Ties use sample count, then name; percentage ties use the lower percentage.";
        Hall = $"★ HALL OF FAME\n\nHighest percentage\n{Percent(s.HighestPercentage)}\n\nLargest imaginary tip\n{Money(s.Largest)}\n\nMost generous city\n{Rank(s.City)}\n\nMost generous state\n{Rank(s.State)}\n\n{s.ZeroTips} zero-tip selections\nThe imaginary staff remembers.";
        Changed(nameof(Dashboard)); Changed(nameof(Hall));
    });
    private static string Percent(decimal? n) => n.HasValue ? $"{n:0.##}%" : "—";
    private static string Money(decimal? n) => n.HasValue ? $"${n:0.00}" : "—";
}
