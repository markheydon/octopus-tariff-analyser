using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Pricing;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Date-picker bounds and presets for one selected meter.
/// </summary>
public sealed class ReportDateSelection
{
    /// <summary>
    /// Selectable day rules for the meter.
    /// </summary>
    public required ReportDateBounds Bounds { get; init; }

    /// <summary>
    /// Quick-pick presets that obey FR-021.
    /// </summary>
    public IReadOnlyList<ReportDatePreset> Presets { get; init; } = [];
}