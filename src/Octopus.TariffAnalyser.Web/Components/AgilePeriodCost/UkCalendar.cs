using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Web.Components.AgilePeriodCost;

/// <summary>
/// UK calendar helpers for the Blazor host (FR-002).
/// </summary>
internal static class UkCalendar
{
    /// <summary>Returns yesterday in the Europe/London time zone.</summary>
    public static DateOnly Yesterday =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, OctopusEnergyTime.EuropeLondon).DateTime)
            .AddDays(-1);
}
