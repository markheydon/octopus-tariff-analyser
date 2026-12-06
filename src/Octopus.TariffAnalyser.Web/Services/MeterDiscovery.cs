using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Import meter listing for one account.
/// </summary>
public sealed class MeterDiscovery
{
    /// <summary>
    /// Import electricity meters on the account.
    /// </summary>
    public IReadOnlyList<RequestFormMeter> Meters { get; init; } = [];

    /// <summary>
    /// Blocking outcome when no import meters exist.
    /// </summary>
    public PeriodCostReport? BlockingReport { get; init; }
}
