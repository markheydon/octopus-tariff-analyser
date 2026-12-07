namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// One linked account row for the picker (number plus short property hint).
/// </summary>
public sealed record AccountChoice(string AccountNumber, string DisplayLabel, bool IsSelectable = true);