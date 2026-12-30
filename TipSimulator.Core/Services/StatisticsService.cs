using TipSimulator.Models;
namespace TipSimulator.Services;

public sealed record Ranking(string Name, decimal Average, int Count);
public sealed record TipStatistics(int Count, decimal Total, decimal? Average, decimal? Largest, decimal? Common,
    int Cities, int States, Ranking? City, Ranking? State, decimal? HighestPercentage, int ZeroTips);
public static class StatisticsService
{
    public static TipStatistics Calculate(IEnumerable<TipRecord> records)
    {
        var all = records.ToList();
        var p = all.Where(t => t.TipPercentage.HasValue).Select(t => t.TipPercentage!.Value).ToList();
        var cities = all.Where(t => !string.IsNullOrWhiteSpace(t.Location?.City) && !string.IsNullOrWhiteSpace(t.Location?.Country))
            .GroupBy(t => $"{t.Location!.City!.Trim()}, {t.Location.StateCode ?? t.Location.State}, {t.Location.Country}", StringComparer.OrdinalIgnoreCase).ToList();
        var states = all.Where(t => !string.IsNullOrWhiteSpace(t.Location?.State) && !string.IsNullOrWhiteSpace(t.Location?.Country))
            .GroupBy(t => $"{t.Location!.State}, {t.Location.Country}", StringComparer.OrdinalIgnoreCase).ToList();
        Ranking? Best(IEnumerable<IGrouping<string, TipRecord>> groups) => groups.Select(g => new { g.Key, Percentages = g.Where(t => t.TipPercentage.HasValue).Select(t => t.TipPercentage!.Value).ToArray() })
            .Where(g => g.Percentages.Length > 0).Select(g => new Ranking(g.Key, g.Percentages.Average(), g.Percentages.Length))
            .OrderByDescending(g => g.Average).ThenByDescending(g => g.Count).ThenBy(g => g.Name).FirstOrDefault();
        return new(all.Count, all.Sum(t => t.TipAmount ?? 0), p.Count > 0 ? p.Average() : null,
            all.Select(t => t.TipAmount).Max(), p.GroupBy(x => x).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => (decimal?)g.Key).FirstOrDefault(),
            cities.Count, states.Count, Best(cities), Best(states), p.Count > 0 ? p.Max() : null,
            all.Count(t => t.TipPercentage == 0 || t.TipAmount == 0));
    }
}
