using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Presentation;

/// <summary>
/// Short supply-site labels for account and meter pickers (not full contact records).
/// </summary>
public static class SupplyLabels
{
    /// <summary>
    /// Builds a one-line property hint from address parts (line 1, town, postcode).
    /// </summary>
    public static string? FormatPropertySummary(string? addressLine1, string? town, string? postcode)
    {
        var parts = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(addressLine1))
        {
            parts.Add(addressLine1.Trim());
        }

        if (!string.IsNullOrWhiteSpace(town))
        {
            parts.Add(town.Trim());
        }

        if (!string.IsNullOrWhiteSpace(postcode))
        {
            parts.Add(postcode.Trim());
        }

        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    /// <summary>
    /// Account picker label: account number plus property hint when known.
    /// </summary>
    public static string FormatAccountChoice(string accountNumber, string? propertySummary)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountNumber);
        return string.IsNullOrWhiteSpace(propertySummary)
            ? accountNumber
            : $"{accountNumber} — {propertySummary}";
    }

    /// <summary>
    /// Meter picker label: serial and MPAN with optional property hint.
    /// </summary>
    public static string FormatMeterChoice(
        string mpan,
        string serialNumber,
        string? propertySummary,
        SupplyFuel fuel = SupplyFuel.Electricity,
        bool includeFuelLabel = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mpan);
        ArgumentException.ThrowIfNullOrWhiteSpace(serialNumber);

        var core = $"{serialNumber} ({mpan})";
        if (includeFuelLabel)
        {
            var fuelLabel = fuel == SupplyFuel.Gas ? "gas" : "electricity";
            core = $"{core}, {fuelLabel}";
        }

        return string.IsNullOrWhiteSpace(propertySummary)
            ? core
            : $"{core} — {propertySummary}";
    }
}