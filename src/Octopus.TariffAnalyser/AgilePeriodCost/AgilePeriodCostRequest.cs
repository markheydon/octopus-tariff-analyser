namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Request to cost one electricity import meter over an inclusive UK period.
/// </summary>
/// <param name="AccountNumber">Account from the allow-list after <see cref="IAgilePeriodCostService.GetAccountsAsync"/>.</param>
/// <param name="MeterPointIdentifier">Electricity import MPAN on that account.</param>
/// <param name="StartDate">Inclusive UK start date.</param>
/// <param name="EndDate">Inclusive UK end date (at most UK yesterday).</param>
public sealed record AgilePeriodCostRequest(
    string AccountNumber,
    string MeterPointIdentifier,
    DateOnly StartDate,
    DateOnly EndDate);
