using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Identifies Octopus Agile import electricity tariffs (FR-014).
/// </summary>
internal static class AgileTariffDetection
{
    /// <summary>
    /// Returns true when the tariff code represents an Agile import electricity product.
    /// </summary>
    public static bool IsAgileImportTariffCode(string tariffCode)
    {
        if (string.IsNullOrWhiteSpace(tariffCode))
        {
            return false;
        }

        if (!TariffCode.TryParse(tariffCode, out var parsed))
        {
            return tariffCode.Contains("AGILE", StringComparison.OrdinalIgnoreCase);
        }

        if (parsed.Fuel != EnergyFuel.Electricity)
        {
            return false;
        }

        return parsed.ProductCode.Contains("AGILE", StringComparison.OrdinalIgnoreCase);
    }
}
