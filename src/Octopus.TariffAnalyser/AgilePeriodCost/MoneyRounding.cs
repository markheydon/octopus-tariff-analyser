namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Billing rounding rules for Agile period cost (FR-005 to FR-008).
/// </summary>
internal static class MoneyRounding
{
    /// <summary>Rounds kWh half-to-even to 0.01 (FR-005).</summary>
    public static decimal RoundKwhHalfToEven(decimal rawKwh) =>
        decimal.Round(rawKwh, 2, MidpointRounding.ToEven);

    /// <summary>Rounds a pence total half away from zero to the nearest whole penny (FR-007, FR-008).</summary>
    public static int RoundPenceHalfAwayFromZero(decimal unroundedPence) =>
        (int)decimal.Round(unroundedPence, 0, MidpointRounding.AwayFromZero);

    /// <summary>Rounds a display decimal half away from zero (FR-010, FR-011 display).</summary>
    public static decimal RoundDisplayHalfAwayFromZero(decimal value, int decimals) =>
        decimal.Round(value, decimals, MidpointRounding.AwayFromZero);
}
