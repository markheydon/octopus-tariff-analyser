namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// Inputs for one Agile period cost analysis after account and meter selection.
/// </summary>
public sealed record AnalysisRequest(
    string AccountNumber,
    string Mpan,
    string MeterSerialNumber,
    DateOnly StartDate,
    DateOnly EndDate)
{
    /// <summary>
    /// Validates calendar date rules before any Octopus reads.
    /// </summary>
    /// <param name="error">Human-readable reason when validation fails.</param>
    /// <returns><see langword="true"/> when the request may proceed.</returns>
    public bool TryValidate([System.Diagnostics.CodeAnalysis.NotNullWhen(false)] out string? error)
    {
        if (string.IsNullOrWhiteSpace(AccountNumber))
        {
            error = "Account number is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Mpan))
        {
            error = "MPAN is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(MeterSerialNumber))
        {
            error = "Meter serial number is required.";
            return false;
        }

        if (EndDate < StartDate)
        {
            error = "End date must be on or after the start date.";
            return false;
        }

        error = null;
        return true;
    }
}
