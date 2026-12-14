namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Recorded or missing consumption for one UK half-hour.
/// </summary>
/// <param name="IntervalStart">Half-hour start instant.</param>
/// <param name="RawKwh">Supplier value; null when the reading is missing.</param>
/// <param name="RoundedKwh">Half-to-even kWh at 0.01 for costing (FR-005).</param>
public sealed record HalfHourConsumption(
    DateTimeOffset IntervalStart,
    decimal? RawKwh,
    decimal RoundedKwh);
