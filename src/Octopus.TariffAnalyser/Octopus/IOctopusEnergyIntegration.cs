using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;

namespace Octopus.TariffAnalyser.Octopus;

/// <summary>
/// Single Octopus SDK boundary for accounts, meters, consumption, and rates (FR-022, constitution I).
/// </summary>
public interface IOctopusEnergyIntegration
{
    /// <summary>Lists accounts visible to the configured API key.</summary>
    Task<Result<IReadOnlyList<AccountSummary>>> GetAccountsAsync(CancellationToken cancellationToken);

    /// <summary>Lists meters on one account with presentation fields.</summary>
    Task<Result<IReadOnlyList<MeterSummary>>> GetMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken);

    /// <summary>Loads agreements and serial metadata for one electricity meter point.</summary>
    Task<Result<MeterAgreementsSnapshot>> GetElectricityMeterAsync(
        string accountNumber,
        string meterPointIdentifier,
        CancellationToken cancellationToken);

    /// <summary>Loads half-hourly import consumption for the inclusive UK period.</summary>
    Task<Result<IReadOnlyList<HalfHourConsumption>>> GetElectricityConsumptionAsync(
        string accountNumber,
        string meterPointIdentifier,
        string meterSerialNumber,
        AnalysisPeriod period,
        CancellationToken cancellationToken);

    /// <summary>Loads standard unit rates for a tariff across the period.</summary>
    Task<Result<IReadOnlyList<TariffChargeRecord>>> GetStandardUnitRatesAsync(
        string tariffCode,
        AnalysisPeriod period,
        CancellationToken cancellationToken);

    /// <summary>Loads standing charges for a tariff across the period.</summary>
    Task<Result<IReadOnlyList<TariffChargeRecord>>> GetStandingChargesAsync(
        string tariffCode,
        AnalysisPeriod period,
        CancellationToken cancellationToken);
}
