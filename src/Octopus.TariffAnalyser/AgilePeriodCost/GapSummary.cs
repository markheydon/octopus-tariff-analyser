namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Summary of excluded or missing half-hours (FR-011).
/// </summary>
/// <param name="HalfHourCount">Total half-hours in this gap category.</param>
/// <param name="CombinedExcludedKwh">Combined supplier-reported kWh for no-published-rate gaps only.</param>
/// <param name="IntervalStarts">Half-hour start instants (full list; UI caps display).</param>
public sealed record GapSummary(
    int HalfHourCount,
    decimal? CombinedExcludedKwh,
    IReadOnlyList<DateTimeOffset> IntervalStarts)
{
    /// <summary>Creates an empty gap summary.</summary>
    public static GapSummary Empty { get; } = new(0, null, Array.Empty<DateTimeOffset>());
}
