namespace TipSimulator.Services;

public static class TipCalculationService
{
    public static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    public static decimal? Percentage(decimal? bill, decimal percentage)
    {
        if (bill < 0 || percentage < 0 || percentage > 10000) throw new ArgumentOutOfRangeException(nameof(percentage));
        return percentage == 0 ? 0 : bill is { } b ? Round(b * percentage / 100) : null;
    }
    public static decimal Custom(decimal amount) => amount < 0 ? throw new ArgumentOutOfRangeException(nameof(amount)) : Round(amount);
}
