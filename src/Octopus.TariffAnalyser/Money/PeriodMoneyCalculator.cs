namespace Octopus.TariffAnalyser.Money;

/// <summary>
/// Aggregates unrounded slot charges and standing charges into period money totals.
/// </summary>
public static class PeriodMoneyCalculator
{
    /// <summary>
    /// Unrounded slot energy charge in pence: rounded consumption times inc-VAT unit rate.
    /// </summary>
    public static decimal UnroundedSlotChargePence(decimal roundedConsumptionKwh, decimal unitRateIncVatPence) =>
        roundedConsumptionKwh * unitRateIncVatPence;

    /// <summary>
    /// Sums unrounded slot charges in pence, then rounds once to the nearest penny (half-to-even).
    /// </summary>
    public static decimal RoundEnergyCostPence(IEnumerable<decimal> unroundedSlotChargesPence) =>
        RoundPence(unroundedSlotChargesPence.Sum());

    /// <summary>
    /// Sums daily standing charges in pence, then rounds once to the nearest penny (half-to-even).
    /// </summary>
    public static decimal RoundStandingChargePence(IEnumerable<decimal> dailyStandingChargesIncVatPence) =>
        RoundPence(dailyStandingChargesIncVatPence.Sum());

    /// <summary>
    /// Period total in pounds from already penny-rounded energy and standing components (no further rounding).
    /// </summary>
    public static decimal PeriodTotalPounds(decimal roundedEnergyCostPence, decimal roundedStandingChargePence) =>
        PenceToPounds(roundedEnergyCostPence) + PenceToPounds(roundedStandingChargePence);

    /// <summary>
    /// Converts a penny-rounded amount in pence to pounds for display.
    /// </summary>
    public static decimal PenceToPounds(decimal pence) => pence / 100m;

    /// <summary>
    /// Rounds a pence amount to the nearest whole penny using half-to-even.
    /// </summary>
    public static decimal RoundPence(decimal pence) =>
        Math.Round(pence, 0, MidpointRounding.ToEven);
}
