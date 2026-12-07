using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Tariffs;

namespace Octopus.TariffAnalyser.Metering;

/// <summary>
/// FR-015 selectability for accounts and meters in the request form.
/// </summary>
public static class MeterSelectability
{
    /// <summary>
    /// Returns whether any agreement on the meter was ever an Agile import tariff.
    /// </summary>
    public static bool HasEverHadAgileImport(IReadOnlyList<MeterAgreement> agreements)
    {
        foreach (var agreement in agreements)
        {
            if (agreement.ParsedTariffCode is { } parsed && AgileTariffRules.IsAgileImport(parsed))
            {
                return true;
            }

            if (AgileTariffRules.TryIsAgileImport(agreement.TariffCode, out _))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns whether the meter may be chosen to run an Agile period report.
    /// </summary>
    public static bool IsSelectableImportElectricity(ImportMeter meter) =>
        meter.Fuel == SupplyFuel.Electricity
        && !meter.IsExport
        && HasEverHadAgileImport(meter.Agreements);
}