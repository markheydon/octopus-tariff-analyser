namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// Fuel type for a supply meter shown in the request form.
/// </summary>
public enum SupplyFuel
{
    /// <summary>Import or export electricity meter point.</summary>
    Electricity,

    /// <summary>Gas meter point.</summary>
    Gas,
}