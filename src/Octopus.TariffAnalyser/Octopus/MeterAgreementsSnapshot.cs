using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Octopus;

/// <summary>
/// Agreements and meter metadata for one electricity meter point.
/// </summary>
/// <param name="MeterSerialNumber">Serial number used for consumption API calls.</param>
/// <param name="IsExport">True for export MPANs.</param>
/// <param name="Agreements">Electricity import/export agreements on the meter point.</param>
public sealed record MeterAgreementsSnapshot(
    string MeterSerialNumber,
    bool IsExport,
    IReadOnlyList<TariffAgreement> Agreements);
