using System.Text.Json.Serialization;
namespace TipSimulator.Models;

public sealed record TipLocation(double? Latitude = null, double? Longitude = null, double? AccuracyMeters = null,
    string? City = null, string? State = null, string? StateCode = null, string? Country = null);

public sealed record TipRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTimeOffset TimestampUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset TimestampLocal { get; init; } = DateTimeOffset.Now;
    public decimal? BillAmount { get; init; }
    public decimal? TipPercentage { get; init; }
    public decimal? TipAmount { get; init; }
    public TipLocation? Location { get; init; }
    public string SelectionKind { get; init; } = "percentage";
    public string? PhotoFileName { get; init; }
    [JsonIgnore]
    public string Summary => TipPercentage is { } p ? $"{p:0.##}% · {(TipAmount is { } a ? $"${a:0.00}" : "No bill configured")}" : $"Custom · ${TipAmount:0.00}";
    [JsonIgnore]
    public string Place => string.Join(", ", new[] { Location?.City, Location?.StateCode ?? Location?.State }.Where(s => !string.IsNullOrWhiteSpace(s))) is { Length: > 0 } place ? place : "Location unavailable";
    [JsonIgnore]
    public string DateLabel => TimestampLocal.ToString("MMM d, yyyy · h:mm tt");
    [JsonIgnore]
    public string GpsLabel => Location?.Latitude is not null && Location.Longitude is not null ? "GPS recorded" : "No GPS";
}

public sealed record AppSettings
{
    public decimal? BillAmount { get; init; }
    public decimal[] Percentages { get; init; } = [15, 20, 25];
    public bool Haptics { get; init; } = true;
    public bool Sound { get; init; }
    public bool RecordLocation { get; init; }
    public int ConfirmationSeconds { get; init; } = 3;
}
