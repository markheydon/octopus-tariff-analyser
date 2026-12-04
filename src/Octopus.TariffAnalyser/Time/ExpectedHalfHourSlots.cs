using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Time;

/// <summary>
/// Enumerates Europe/London half-hour slot starts for an inclusive calendar date range.
/// </summary>
public static class ExpectedHalfHourSlots
{
    /// <summary>
    /// Returns each half-hour start instant from local midnight on <paramref name="startDate"/>
    /// through local midnight after <paramref name="endDate"/> (exclusive), including
    /// short and long clock-change days.
    /// </summary>
    public static IEnumerable<DateTimeOffset> Enumerate(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            yield break;
        }

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            foreach (var slotStart in EnumerateDay(date))
            {
                yield return slotStart;
            }
        }
    }

    /// <summary>
    /// Half-hour starts on one local calendar day between London midnights, stepping 30 minutes.
    /// Spring-forward gaps contain no instants; autumn repeated hours include every instant.
    /// </summary>
    public static IEnumerable<DateTimeOffset> EnumerateDay(DateOnly date)
    {
        var instantStart = OctopusEnergyTime.AssumeEuropeLondon(LocalMidnight(date));
        var instantEnd = OctopusEnergyTime.AssumeEuropeLondon(LocalMidnight(date.AddDays(1)));

        for (var instant = instantStart; instant < instantEnd; instant = instant.AddMinutes(30))
        {
            yield return instant;
        }
    }

    private static DateTime LocalMidnight(DateOnly date) =>
        new(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Unspecified);
}
