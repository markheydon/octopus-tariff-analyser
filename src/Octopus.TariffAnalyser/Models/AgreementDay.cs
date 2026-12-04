namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// One Europe/London calendar day within the request range under a single agreement.
/// </summary>
public sealed record AgreementDay(
    DateOnly Date,
    decimal StandingChargeIncVatPence,
    bool RatesComplete);
