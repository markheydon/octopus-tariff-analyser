namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Meter row for selection (FR-014, FR-020).
/// </summary>
/// <param name="MeterPointIdentifier">MPAN, MPRN, or equivalent meter point id.</param>
/// <param name="FuelLabel">Everyday fuel label shown to the household.</param>
/// <param name="PropertyAddress">Property address when several properties share an account.</param>
/// <param name="CanCostAgileImport">True when the meter has Agile import history.</param>
/// <param name="IsSelectableForAgileCost">True when period cost may be requested for this meter.</param>
/// <param name="IneligibleReason">Short explanation when not selectable.</param>
public sealed record MeterSummary(
    string MeterPointIdentifier,
    string FuelLabel,
    string PropertyAddress,
    bool CanCostAgileImport,
    bool IsSelectableForAgileCost,
    string? IneligibleReason);
