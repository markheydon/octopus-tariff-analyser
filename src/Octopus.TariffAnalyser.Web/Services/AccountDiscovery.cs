using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Viewer account discovery for the report form.
/// </summary>
public sealed class AccountDiscovery
{
    /// <summary>
    /// Account numbers linked to the API key.
    /// </summary>
    public IReadOnlyList<string> AccountNumbers { get; init; } = [];

    /// <summary>
    /// Blocking outcome when discovery cannot continue.
    /// </summary>
    public PeriodCostReport? BlockingReport { get; init; }
}
