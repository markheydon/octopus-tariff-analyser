using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// One quick-pick preset label and inclusive local date range.
/// </summary>
public sealed record ReportDatePreset(string Label, DateOnly Start, DateOnly End);

/// <summary>
/// Builds FR-021 date-range presets for the request form.
/// </summary>
public static class ReportDatePresetBuilder
{
    /// <summary>
    /// Builds preset ranges that lie in one Agile agreement and only on selectable days.
    /// </summary>
    public static IReadOnlyList<ReportDatePreset> Build(ReportDateBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        if (bounds.LatestSelectableEnd is not { } latestEnd)
        {
            return [];
        }

        var presets = new List<ReportDatePreset>();
        var today = bounds.LondonToday;
        var yesterday = today.AddDays(-1);

        var last7End = yesterday <= latestEnd ? yesterday : latestEnd;
        if (TryAddPreset(bounds, presets, "Last 7 days", last7End.AddDays(-6), last7End))
        {
            // FR-021 last-7 rule applied via TryAddPreset (end never includes today).
        }

        var inclusiveEnd = bounds.IsSelectable(today) ? today : latestEnd;
        TryAddPreset(bounds, presets, "Yesterday", yesterday, yesterday);
        TryAddPreset(bounds, presets, "Last 30 days", inclusiveEnd.AddDays(-29), inclusiveEnd);

        var monthStart = new DateOnly(today.Year, today.Month, 1);
        TryAddPreset(bounds, presets, "This month", monthStart, inclusiveEnd);

        var yearStart = new DateOnly(today.Year, 1, 1);
        TryAddPreset(bounds, presets, "This year", yearStart, inclusiveEnd);

        var lastMonthEnd = monthStart.AddDays(-1);
        var lastMonthStart = new DateOnly(lastMonthEnd.Year, lastMonthEnd.Month, 1);
        TryAddPreset(bounds, presets, "Last month", lastMonthStart, lastMonthEnd);

        return presets;
    }

    private static bool TryAddPreset(
        ReportDateBounds bounds,
        List<ReportDatePreset> presets,
        string label,
        DateOnly start,
        DateOnly end)
    {
        if (end < start)
        {
            return false;
        }

        if (label == "Last 7 days")
        {
            var segment = AgileAgreementSegments.SegmentContaining(end, bounds.AgileSegments);
            if (segment is null || end < segment.Start)
            {
                return false;
            }

            if (start < segment.Start)
            {
                start = segment.Start;
            }
        }

        if (!bounds.AllDaysSelectable(start, end))
        {
            return false;
        }

        if (!bounds.IsSingleAgreementRange(start, end))
        {
            return false;
        }

        presets.Add(new ReportDatePreset(label, start, end));
        return true;
    }
}