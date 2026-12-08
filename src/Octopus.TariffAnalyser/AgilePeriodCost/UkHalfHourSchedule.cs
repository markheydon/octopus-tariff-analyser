using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Enumerates UK half-hour start instants for an analysis period, including clock changes (FR-002).
/// </summary>
public static class UkHalfHourSchedule
{
    /// <summary>
    /// Returns half-hour starts from the start of <paramref name="period"/>'s first day
    /// up to but not including midnight after the end day (UK local).
    /// </summary>
    public static IReadOnlyList<DateTimeOffset> EnumerateHalfHourStarts(AnalysisPeriod period)
    {
        var tz = OctopusEnergyTime.EuropeLondon;
        var periodStart = ToUkMidnight(period.StartDate, tz);
        var periodEndExclusive = ToUkMidnight(period.EndDate.AddDays(1), tz);

        var results = new List<DateTimeOffset>();
        var day = period.StartDate;
        var lastDay = period.EndDate;

        while (day <= lastDay)
        {
            foreach (var start in EnumerateHalfHoursOnCalendarDay(day, tz))
            {
                if (start >= periodStart && start < periodEndExclusive)
                {
                    results.Add(start);
                }
            }

            day = day.AddDays(1);
        }

        return results;
    }

    /// <summary>
    /// Gets the UK calendar date for a half-hour start (FR-002).
    /// </summary>
    public static DateOnly GetUkCalendarDate(DateTimeOffset intervalStart)
    {
        var local = TimeZoneInfo.ConvertTime(intervalStart, OctopusEnergyTime.EuropeLondon);
        return DateOnly.FromDateTime(local.DateTime);
    }

    private static List<DateTimeOffset> EnumerateHalfHoursOnCalendarDay(DateOnly day, TimeZoneInfo tz)
    {
        var nextDay = day.AddDays(1);
        var dayStart = ToUkMidnight(day, tz);
        var nextDayStart = ToUkMidnight(nextDay, tz);

        var candidates = new List<DateTimeOffset>();
        var localDate = day.ToDateTime(TimeOnly.MinValue);
        var localEnd = nextDay.ToDateTime(TimeOnly.MinValue);

        while (localDate < localEnd)
        {
            AddLocalHalfHourCandidates(localDate, tz, candidates, dayStart, nextDayStart);
            localDate = localDate.AddMinutes(30);
        }

        candidates.Sort(static (a, b) => a.UtcDateTime.CompareTo(b.UtcDateTime));
        return candidates;
    }

    private static void AddLocalHalfHourCandidates(
        DateTime localWallClock,
        TimeZoneInfo tz,
        List<DateTimeOffset> candidates,
        DateTimeOffset dayStart,
        DateTimeOffset nextDayStart)
    {
        if (tz.IsInvalidTime(localWallClock))
        {
            return;
        }

        if (tz.IsAmbiguousTime(localWallClock))
        {
            foreach (var offset in tz.GetAmbiguousTimeOffsets(localWallClock))
            {
                var instant = new DateTimeOffset(localWallClock, offset);
                if (instant >= dayStart && instant < nextDayStart)
                {
                    candidates.Add(instant);
                }
            }

            return;
        }

        var mapped = OctopusEnergyTime.AssumeEuropeLondon(localWallClock);
        if (mapped >= dayStart && mapped < nextDayStart)
        {
            candidates.Add(mapped);
        }
    }

    private static DateTimeOffset ToUkMidnight(DateOnly date, TimeZoneInfo tz)
    {
        var midnight = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        return OctopusEnergyTime.AssumeEuropeLondon(midnight);
    }
}
