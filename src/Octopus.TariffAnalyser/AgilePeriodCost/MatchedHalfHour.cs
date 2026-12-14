namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Half-hour included in the energy charge (FR-006).
/// </summary>
/// <param name="IntervalStart">Half-hour start instant.</param>
/// <param name="RoundedKwh">FR-005 rounded consumption.</param>
/// <param name="UnitRatePencePerKwh">VAT-inclusive published unit rate.</param>
/// <param name="EnergyChargePence">Unrounded pence (rounded only at period total).</param>
public sealed record MatchedHalfHour(
    DateTimeOffset IntervalStart,
    decimal RoundedKwh,
    decimal UnitRatePencePerKwh,
    decimal EnergyChargePence);
