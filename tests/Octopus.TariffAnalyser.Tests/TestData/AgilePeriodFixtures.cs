using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Tests.TestData;

/// <summary>
/// Test builders for slots, tariff charges, and standing charges without live API calls.
/// </summary>
public static class AgilePeriodFixtures
{
    /// <summary>
    /// Wire-format Agile import tariff used in tests.
    /// </summary>
    public const string AgileTariffCodeWire = "E-1R-AGILE-FLEX-22-11-25-C";

    /// <summary>
    /// Parsed Agile tariff code from <see cref="AgileTariffCodeWire"/>.
    /// </summary>
    public static TariffCode AgileTariffCode { get; } = TariffCode.Parse(AgileTariffCodeWire);

    /// <summary>
    /// Builds a standard unit rate row valid for the half-open interval <c>[from, to)</c>.
    /// </summary>
    public static TariffCharge UnitRate(
        decimal valueIncVatPence,
        DateTimeOffset validFrom,
        DateTimeOffset? validTo = null,
        decimal? valueExcVatPence = null) =>
        new()
        {
            ValueIncVat = valueIncVatPence,
            ValueExcVat = valueExcVatPence ?? valueIncVatPence / 1.05m,
            ValidFrom = validFrom,
            ValidTo = validTo,
        };

    /// <summary>
    /// Builds a standing charge row for one day at the given inc-VAT pence per day.
    /// </summary>
    public static TariffCharge StandingCharge(
        decimal valueIncVatPencePerDay,
        DateTimeOffset validFrom,
        DateTimeOffset? validTo = null) =>
        UnitRate(valueIncVatPencePerDay, validFrom, validTo);

    /// <summary>
    /// Creates a priced slot with rounded consumption and unit rate applied.
    /// </summary>
    public static HalfHourSlot PricedSlot(
        DateTimeOffset localStart,
        decimal consumptionKwh,
        decimal unitRateIncVatPence,
        decimal roundedConsumptionKwh)
    {
        return new HalfHourSlot
        {
            LocalStart = localStart,
            ConsumptionKwh = consumptionKwh,
            RoundedConsumptionKwh = roundedConsumptionKwh,
            UnitRateIncVatPence = unitRateIncVatPence,
            Classification = SlotClassification.Priced,
        };
    }

    /// <summary>
    /// Returns expected slot starts for a single local day.
    /// </summary>
    public static IReadOnlyList<DateTimeOffset> ExpectedSlotsForDay(DateOnly date) =>
        ExpectedHalfHourSlots.EnumerateDay(date).ToList();

    /// <summary>
    /// One import meter with a single Agile agreement covering all of 2024.
    /// </summary>
    public static ImportMeter SampleImportMeter() =>
        new(
            Mpan: "1234567890123",
            SerialNumber: "SAMPLE123",
            Agreements:
            [
                new MeterAgreement(
                    AgileTariffCodeWire,
                    AgileTariffCode,
                    new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    null),
            ]);
}
