using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Tariffs;

/// <summary>
/// Rules for identifying Agile import agreements from tariff codes.
/// </summary>
public static class AgileTariffRules
{
    /// <summary>
    /// Returns whether <paramref name="code"/> is an electricity single-register Agile import tariff.
    /// </summary>
    public static bool IsAgileImport(TariffCode code) =>
        code.Fuel == EnergyFuel.Electricity
        && code.RegisterKind == TariffRegisterKind.SingleRegister
        && code.ProductCode.StartsWith("AGILE", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Parses a wire-format tariff code and returns whether it is an in-scope Agile import tariff.
    /// </summary>
    public static bool TryIsAgileImport(string tariffCode, out TariffCode parsed)
    {
        if (!TariffCode.TryParse(tariffCode, out parsed))
        {
            parsed = default;
            return false;
        }

        return IsAgileImport(parsed);
    }
}
