using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Models;

/// <summary>
/// One import electricity meter row derived from account discovery.
/// </summary>
public sealed record ImportMeter(
    string Mpan,
    string SerialNumber,
    IReadOnlyList<MeterAgreement> Agreements,
    string? PropertySummary = null,
    SupplyFuel Fuel = SupplyFuel.Electricity,
    bool IsExport = false);

/// <summary>
/// Tariff agreement validity on a meter.
/// </summary>
public sealed record MeterAgreement(
    string TariffCode,
    TariffCode? ParsedTariffCode,
    DateTimeOffset ValidFrom,
    DateTimeOffset? ValidTo);

/// <summary>
/// Tariff agreement summary shown on a priced report.
/// </summary>
public sealed record AgreementInfo(
    string TariffCode,
    DateOnly CoverageStart,
    DateOnly CoverageEnd);
