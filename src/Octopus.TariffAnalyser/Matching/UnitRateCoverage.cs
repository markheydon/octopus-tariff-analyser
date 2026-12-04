using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Matching;

/// <summary>
/// Counts published unit rate rows covering a half-hour slot start.
/// </summary>
public static class UnitRateCoverage
{
    /// <summary>
    /// Returns how many <paramref name="rates"/> have an interval <c>[ValidFrom, ValidTo)</c>
    /// containing <paramref name="slotStart"/> (<c>ValidTo == null</c> is open-ended).
    /// </summary>
    public static int CountCoveringRates(DateTimeOffset slotStart, IReadOnlyList<TariffCharge> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        var count = 0;
        foreach (var rate in rates)
        {
            if (CoversInstant(rate, slotStart))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Returns whether exactly one rate covers the slot start.
    /// </summary>
    public static bool HasExactlyOneCoveringRate(DateTimeOffset slotStart, IReadOnlyList<TariffCharge> rates) =>
        CountCoveringRates(slotStart, rates) == 1;

    /// <summary>
    /// Returns the sole covering rate when exactly one row covers <paramref name="instant"/>; otherwise null.
    /// </summary>
    public static TariffCharge? TryGetSingleCoveringCharge(DateTimeOffset instant, IReadOnlyList<TariffCharge> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);

        TariffCharge? match = null;
        foreach (var rate in rates)
        {
            if (!CoversInstant(rate, instant))
            {
                continue;
            }

            if (match is not null)
            {
                return null;
            }

            match = rate;
        }

        return match;
    }

    private static bool CoversInstant(TariffCharge rate, DateTimeOffset instant) =>
        rate.ValidFrom <= instant && (rate.ValidTo is null || instant < rate.ValidTo);
}
