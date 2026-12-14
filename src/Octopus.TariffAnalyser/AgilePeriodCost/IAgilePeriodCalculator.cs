namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Deterministic Agile period calculator (FR-004 to FR-011, FR-017; no Octopus I/O).
/// </summary>
public interface IAgilePeriodCalculator
{
    /// <summary>
    /// Computes period cost for one agreement and supplied consumption and charge windows.
    /// </summary>
    PeriodCostResult Calculate(
        AnalysisPeriod period,
        TariffAgreement agreement,
        IReadOnlyList<HalfHourConsumption> consumption,
        IReadOnlyList<TariffChargeRecord> unitRates,
        IReadOnlyList<TariffChargeRecord> standingCharges);
}
