using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// One meter row on the request form, including gas and export points.
/// </summary>
public sealed record RequestFormMeter(
    string PointIdentifier,
    string SerialNumber,
    string? FuelLabel,
    bool IsExport,
    bool Selectable,
    IReadOnlyList<MeterAgreement> Agreements,
    string? PropertySummary)
{
    /// <summary>
    /// Converts a selectable import electricity meter for pricing.
    /// </summary>
    public ImportMeter ToImportMeter() =>
        new(PointIdentifier, SerialNumber, Agreements, PropertySummary);
}
