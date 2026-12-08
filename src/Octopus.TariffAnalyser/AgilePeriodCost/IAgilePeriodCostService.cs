using Octopus.TariffAnalyser.AgilePeriodCost.Errors;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Loads accounts and meters permitted by the configured customer access, and computes Agile period costs.
/// </summary>
public interface IAgilePeriodCostService
{
    /// <summary>Returns accounts with display addresses. Maps SDK failures to <see cref="AgilePeriodCostError"/>.</summary>
    Task<Result<IReadOnlyList<AccountSummary>>> GetAccountsAsync(CancellationToken cancellationToken);

    /// <summary>Meters for one account with everyday fuel labels.</summary>
    Task<Result<IReadOnlyList<MeterSummary>>> GetMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken);

    /// <summary>Default analysis period per FR-003 for the selected import meter.</summary>
    Task<Result<AnalysisPeriod>> GetDefaultPeriodAsync(
        string accountNumber,
        string meterPointIdentifier,
        CancellationToken cancellationToken);

    /// <summary>Computes period cost for one import meter and inclusive UK dates.</summary>
    Task<Result<PeriodCostResult>> GetPeriodCostAsync(
        AgilePeriodCostRequest request,
        CancellationToken cancellationToken);
}
