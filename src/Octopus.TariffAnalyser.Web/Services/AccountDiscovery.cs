using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Viewer account discovery for the report form.
/// </summary>
public sealed class AccountDiscovery
{
    /// <summary>
    /// Accounts the API key can load, with picker labels.
    /// </summary>
    public IReadOnlyList<AccountChoice> Accounts { get; init; } = [];

    /// <summary>
    /// Account numbers linked to the API key.
    /// </summary>
    public IReadOnlyList<string> AccountNumbers =>
        Accounts.Select(a => a.AccountNumber).ToList();

    /// <summary>
    /// Blocking outcome when discovery cannot continue.
    /// </summary>
    public PeriodCostReport? BlockingReport { get; init; }
}
