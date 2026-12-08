namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Half-hour with no reported consumption value (FR-011).
/// </summary>
/// <param name="IntervalStart">Half-hour start instant.</param>
public sealed record MissingHalfHour(DateTimeOffset IntervalStart);
