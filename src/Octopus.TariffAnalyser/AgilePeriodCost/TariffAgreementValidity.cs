using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// UK calendar bounds for tariff agreements using exclusive <see cref="TariffAgreement.ValidTo"/> instants.
/// </summary>
public static class TariffAgreementValidity
{
    private static readonly TimeZoneInfo Uk = OctopusEnergyTime.EuropeLondon;

    /// <summary>
    /// First UK calendar day covered by the agreement.
    /// </summary>
    public static DateOnly StartUkDate(TariffAgreement agreement) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(agreement.ValidFrom, Uk).DateTime);

    /// <summary>
    /// Last UK calendar day covered when <see cref="TariffAgreement.ValidTo"/> is set; otherwise null for open-ended agreements.
    /// </summary>
    public static DateOnly? LastCoveredUkDate(TariffAgreement agreement)
    {
        if (agreement.ValidTo is not { } validTo)
        {
            return null;
        }

        var lastInstant = validTo.AddTicks(-1);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(lastInstant, Uk).DateTime);
    }

    /// <summary>
    /// Last covered UK day, or <see cref="DateOnly.MaxValue"/> when the agreement is open-ended.
    /// </summary>
    public static DateOnly LastCoveredUkDateOrMax(TariffAgreement agreement) =>
        LastCoveredUkDate(agreement) ?? DateOnly.MaxValue;

    /// <summary>
    /// True when the UK calendar day lies within the agreement's validity window.
    /// </summary>
    public static bool CoversUkCalendarDay(TariffAgreement agreement, DateOnly day)
    {
        if (StartUkDate(agreement) > day)
        {
            return false;
        }

        return LastCoveredUkDateOrMax(agreement) >= day;
    }
}
