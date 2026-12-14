using System.Globalization;

namespace Octopus.TariffAnalyser.Web.Components.AgilePeriodCost;

/// <summary>
/// Display formatting for period cost figures (FR-016).
/// </summary>
internal static class PeriodCostFormatting
{
    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");

    public static string FormatPounds(int pence, bool isCredit)
    {
        var amount = Math.Abs(pence) / 100m;
        var formatted = amount.ToString("0.00", UkCulture);
        return isCredit && pence < 0 ? $"Credit of £{formatted}" : $"£{formatted}";
    }

    public static string FormatKwh(decimal kwh) => $"{kwh.ToString("0.00", UkCulture)} kWh";

    public static string FormatRate(decimal? ratePencePerKwh) =>
        ratePencePerKwh is { } rate
            ? $"{rate.ToString("0.00", UkCulture)} p/kWh"
            : "Not enough electricity included to show an average unit rate.";
}
