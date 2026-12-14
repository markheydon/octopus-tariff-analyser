namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Account row for selection (FR-019).
/// </summary>
/// <param name="AccountNumber">Octopus account number.</param>
/// <param name="DisplayAddress">Primary label; null when the supplier returned no address.</param>
public sealed record AccountSummary(string AccountNumber, string? DisplayAddress);
