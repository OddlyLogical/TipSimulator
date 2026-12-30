using TipSimulator.Models;
namespace TipSimulator.Services;

public interface ILocationProvider { Task<TipLocation?> GetAsync(CancellationToken token); }
public sealed class LocationService(ILocationProvider provider)
{
    public async Task<TipLocation?> CaptureAsync(bool enabled, TimeSpan? timeout = null)
    {
        if (!enabled) return null;
        using var cancel = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(12));
        try { return await provider.GetAsync(cancel.Token).WaitAsync(cancel.Token); }
        catch (Exception) { return null; } // Location must never prevent recording a tip.
    }
}

public static class UsStates
{
    private const string Values = "AL=Alabama|AK=Alaska|AZ=Arizona|AR=Arkansas|CA=California|CO=Colorado|CT=Connecticut|DE=Delaware|FL=Florida|GA=Georgia|HI=Hawaii|ID=Idaho|IL=Illinois|IN=Indiana|IA=Iowa|KS=Kansas|KY=Kentucky|LA=Louisiana|ME=Maine|MD=Maryland|MA=Massachusetts|MI=Michigan|MN=Minnesota|MS=Mississippi|MO=Missouri|MT=Montana|NE=Nebraska|NV=Nevada|NH=New Hampshire|NJ=New Jersey|NM=New Mexico|NY=New York|NC=North Carolina|ND=North Dakota|OH=Ohio|OK=Oklahoma|OR=Oregon|PA=Pennsylvania|RI=Rhode Island|SC=South Carolina|SD=South Dakota|TN=Tennessee|TX=Texas|UT=Utah|VT=Vermont|VA=Virginia|WA=Washington|WV=West Virginia|WI=Wisconsin|WY=Wyoming|DC=District of Columbia|PR=Puerto Rico|GU=Guam|VI=U.S. Virgin Islands|AS=American Samoa|MP=Northern Mariana Islands";
    public static (string? Name, string? Code) Normalize(string? state, string? country)
    {
        if (country is null || !(country.Equals("US", StringComparison.OrdinalIgnoreCase) || country.Equals("United States", StringComparison.OrdinalIgnoreCase))) return (state, null);
        foreach (var item in Values.Split('|')) { var pair = item.Split('='); if (string.Equals(state?.Trim(), pair[0], StringComparison.OrdinalIgnoreCase) || string.Equals(state?.Trim(), pair[1], StringComparison.OrdinalIgnoreCase)) return (pair[1], pair[0]); }
        return (state, null);
    }
}
