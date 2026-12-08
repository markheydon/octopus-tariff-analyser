namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// VAT-inclusive standing charge or unit rate window used by the calculator.
/// </summary>
/// <param name="ValueIncVatPence">Pence per day or per kWh including VAT.</param>
/// <param name="ValidFrom">Charge period start (half-open interval).</param>
/// <param name="ValidTo">Charge period end, or null when open-ended.</param>
public sealed record TariffChargeRecord(
    decimal ValueIncVatPence,
    DateTimeOffset ValidFrom,
    DateTimeOffset? ValidTo);
