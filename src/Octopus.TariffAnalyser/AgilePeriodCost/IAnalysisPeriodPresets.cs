using System.Diagnostics.CodeAnalysis;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// UK calendar period presets without I/O (FR-003a).
/// </summary>
public interface IAnalysisPeriodPresets
{
    /// <summary>
    /// Computes preset ranges; end date respects an existing customer end or yesterday (FR-003a).
    /// </summary>
    /// <param name="kind">Preset to apply.</param>
    /// <param name="customerEndDate">Customer-selected end when valid; otherwise null for yesterday.</param>
    /// <param name="ukYesterday">UK yesterday used when <paramref name="customerEndDate"/> is null.</param>
    AnalysisPeriod Compute(PresetKind kind, DateOnly? customerEndDate, DateOnly ukYesterday);

    /// <summary>Returns true when dates pass FR-002 (inclusive, end at most yesterday, twelve-month cap).</summary>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Matches application contract parameter names.")]
    bool IsValidRange(DateOnly start, DateOnly end, DateOnly ukYesterday);

    /// <summary>Earliest allowed start for an end date per FR-002 month-end clamping.</summary>
    DateOnly MinStartDateForEnd(DateOnly endDate);
}
