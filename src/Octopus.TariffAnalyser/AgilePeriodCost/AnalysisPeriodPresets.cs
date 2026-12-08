using System.Diagnostics.CodeAnalysis;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// UK calendar period presets (FR-003a).
/// </summary>
public sealed class AnalysisPeriodPresets : IAnalysisPeriodPresets
{
    /// <inheritdoc />
    public AnalysisPeriod Compute(PresetKind kind, DateOnly? customerEndDate, DateOnly ukYesterday)
    {
        var end = customerEndDate is { } customerEnd && customerEnd <= ukYesterday
            ? customerEnd
            : ukYesterday;

        return kind switch
        {
            PresetKind.Last7Days => new AnalysisPeriod(end.AddDays(-6), end),
            PresetKind.Last30Days => new AnalysisPeriod(end.AddDays(-29), end),
            PresetKind.ThisWeek => ComputeWeekContaining(end, clipEndTo: end),
            PresetKind.LastWeek => ComputeLastWeek(ukYesterday),
            PresetKind.ThisMonth => new AnalysisPeriod(new DateOnly(end.Year, end.Month, 1), end),
            PresetKind.LastMonth => ComputePreviousMonth(end),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown preset kind."),
        };
    }

    /// <inheritdoc />
    public DateOnly MinStartDateForEnd(DateOnly endDate) => endDate.AddMonths(-12);

    /// <inheritdoc />
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Matches application contract parameter names.")]
    public bool IsValidRange(DateOnly start, DateOnly end, DateOnly ukYesterday) =>
        start <= end && end <= ukYesterday && start >= MinStartDateForEnd(end);

    private static AnalysisPeriod ComputeLastWeek(DateOnly ukYesterday)
    {
        var thisWeek = ComputeWeekContaining(ukYesterday, clipEndTo: null);
        var lastMonday = thisWeek.StartDate.AddDays(-7);
        return new AnalysisPeriod(lastMonday, lastMonday.AddDays(6));
    }

    private static AnalysisPeriod ComputeWeekContaining(DateOnly anchor, DateOnly? clipEndTo)
    {
        var daysSinceMonday = ((int)anchor.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var monday = anchor.AddDays(-daysSinceMonday);

        var sunday = monday.AddDays(6);
        if (clipEndTo is { } clip && sunday > clip)
        {
            sunday = clip;
        }

        if (monday > sunday)
        {
            monday = sunday;
        }

        return new AnalysisPeriod(monday, sunday);
    }

    private static AnalysisPeriod ComputePreviousMonth(DateOnly anchor)
    {
        var firstOfThisMonth = new DateOnly(anchor.Year, anchor.Month, 1);
        var lastOfPrevious = firstOfThisMonth.AddDays(-1);
        var firstOfPrevious = new DateOnly(lastOfPrevious.Year, lastOfPrevious.Month, 1);
        return new AnalysisPeriod(firstOfPrevious, lastOfPrevious);
    }
}
