using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Time;

/// <summary>
/// Converts inclusive local date ranges to Europe/London instants for API queries.
/// </summary>
public static class AnalysisPeriod
{
    /// <summary>
    /// Inclusive range start at local midnight on <paramref name="startDate"/>.
    /// </summary>
    public static DateTimeOffset RangeStartInstant(DateOnly startDate) =>
        OctopusEnergyTime.AssumeEuropeLondon(LocalMidnight(startDate));

    /// <summary>
    /// Exclusive range end at local midnight after <paramref name="endDate"/>.
    /// </summary>
    public static DateTimeOffset RangeEndExclusiveInstant(DateOnly endDate) =>
        OctopusEnergyTime.AssumeEuropeLondon(LocalMidnight(endDate.AddDays(1)));

    private static DateTime LocalMidnight(DateOnly date) =>
        new(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Unspecified);
}
