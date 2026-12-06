using BlazorBlueprint.Components;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Date picker constraints and presets for one selected meter.
/// </summary>
public sealed class AgilePeriodDatePickerContext
{
    /// <summary>
    /// True when agreement dates on the meter define the calendar window.
    /// </summary>
    public required bool BoundsKnown { get; init; }

    /// <summary>
    /// Earliest selectable inclusive date on the date picker control.
    /// </summary>
    public required DateOnly MinDate { get; init; }

    /// <summary>
    /// Latest selectable inclusive date on the date picker control.
    /// </summary>
    public required DateOnly MaxDate { get; init; }

    /// <summary>
    /// Returns true when a day cannot be chosen.
    /// </summary>
    public required Func<DateTime, bool> IsDateDisabled { get; init; }

    /// <summary>
    /// Quick-pick presets for the date range picker.
    /// </summary>
    public required IReadOnlyList<DateRangeQuickPick> Presets { get; init; }
}
