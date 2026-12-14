namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Reported consumption with no published unit rate (FR-011).
/// </summary>
/// <param name="IntervalStart">Half-hour start instant.</param>
/// <param name="UnroundedKwh">Supplier-reported kWh before FR-005 rounding.</param>
public sealed record ExcludedHalfHour(DateTimeOffset IntervalStart, decimal UnroundedKwh);
