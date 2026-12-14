namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Electricity import tariff agreement on a meter point (FR-013, FR-014).
/// </summary>
/// <param name="TariffCode">Octopus tariff code wire value.</param>
/// <param name="ValidFrom">Agreement start instant.</param>
/// <param name="ValidTo">Exclusive agreement end instant, or null when open-ended.</param>
/// <param name="IsAgileImport">True for Agile import electricity products.</param>
public sealed record TariffAgreement(
    string TariffCode,
    DateTimeOffset ValidFrom,
    DateTimeOffset? ValidTo,
    bool IsAgileImport);
