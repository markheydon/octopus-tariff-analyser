using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Presentation;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Outcome of one report run for the Agile period page.
/// </summary>
public sealed class AgilePeriodRunResult
{
    /// <summary>
    /// Primary report for layout and copy.
    /// </summary>
    public required PeriodCostReport Report { get; init; }

    /// <summary>
    /// Classified slots when pricing ran; empty on early refusals.
    /// </summary>
    public IReadOnlyList<HalfHourSlot> Slots { get; init; } = [];

    /// <summary>
    /// Daily unrounded energy bars when at least one slot priced.
    /// </summary>
    public IReadOnlyList<DailyEnergyBarPoint> DailyBars { get; init; } = [];
}
