using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Money;
using Octopus.TariffAnalyser.Pricing;
using Octopus.TariffAnalyser.Tests.TestData;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Consumption;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Tests.Pricing;

public sealed class PeriodCostCalculatorCompleteTests
{
    private static readonly DateOnly MarchStart = new(2024, 3, 1);
    private static readonly DateOnly MarchEnd = new(2024, 3, 31);

    [Fact]
    public void Calculate_CompleteMarchStylePeriod_ReportsHistoricalAgileFigures()
    {
        const decimal consumptionKwh = 0.1m;
        const decimal unitRatePence = 25.5m;
        const decimal standingPencePerDay = 45.5m;

        var request = SampleRequest(MarchStart, MarchEnd);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var consumption = AllSlotConsumption(MarchStart, MarchEnd, consumptionKwh);
        var unitRates = OpenEndedFrom(MarchStart, unitRatePence);
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), standingPencePerDay);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        var slotCount = ExpectedHalfHourSlots.Enumerate(MarchStart, MarchEnd).Count();
        var roundedPerSlot = ConsumptionRounding.RoundKwh(consumptionKwh);
        var expectedPricedKwh = slotCount * roundedPerSlot;
        var unroundedCharges = Enumerable.Repeat(
            PeriodMoneyCalculator.UnroundedSlotChargePence(roundedPerSlot, unitRatePence),
            slotCount);
        var expectedEnergyPence = PeriodMoneyCalculator.RoundEnergyCostPence(unroundedCharges);
        var expectedStandingPence = PeriodMoneyCalculator.RoundStandingChargePence(
            Enumerable.Repeat(standingPencePerDay, 31));

        Assert.Equal(ReportOutcome.Complete, report.Outcome);
        Assert.Equal(PeriodCoverage.Complete, report.Coverage);
        Assert.Equal("Historical Agile cost for this meter and range", report.Label);
        Assert.Equal("Including VAT", report.VatBasis);
        Assert.NotNull(report.Agreement);
        Assert.Equal(AgilePeriodFixtures.AgileTariffCodeWire, report.Agreement.TariffCode);
        Assert.Equal(MarchStart, report.Agreement.CoverageStart);
        Assert.Equal(MarchEnd, report.Agreement.CoverageEnd);
        Assert.Equal(expectedPricedKwh, report.PricedConsumptionKwh);
        Assert.Equal(0m, report.UnpricedConsumptionKwh);
        Assert.Equal(PeriodMoneyCalculator.PenceToPounds(expectedEnergyPence), report.EnergyCostPounds);
        Assert.Equal(PeriodMoneyCalculator.PenceToPounds(expectedStandingPence), report.StandingChargePounds);
        Assert.Equal(31, report.StandingChargeDayCount);
        Assert.Equal(
            EffectiveAverageUnitRate.Compute(expectedEnergyPence, expectedPricedKwh),
            report.EffectiveAverageUnitRatePencePerKwh);
        Assert.Empty(report.UnmatchedSlots);
    }

    [Fact]
    public void Calculate_CompletePeriod_PeriodTotalEqualsRoundedEnergyPlusRoundedStanding()
    {
        var request = SampleRequest(MarchStart, MarchEnd);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var consumption = AllSlotConsumption(MarchStart, MarchEnd, 0.12m);
        var unitRates = OpenEndedFrom(MarchStart, 18.75m);
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 52.25m);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        Assert.Equal(ReportOutcome.Complete, report.Outcome);
        Assert.NotNull(report.EnergyCostPounds);
        Assert.NotNull(report.StandingChargePounds);
        Assert.NotNull(report.PeriodTotalPounds);
        Assert.Equal(report.EnergyCostPounds + report.StandingChargePounds, report.PeriodTotalPounds);
    }

    [Fact]
    public void Calculate_NegativeUnitRate_ReducesEnergyCostVersusAllPositiveRates()
    {
        var day = new DateOnly(2024, 6, 15);
        const decimal consumptionKwh = 0.5m;
        const decimal positiveRatePence = 20m;
        const decimal negativeRatePence = -12.5m;

        var request = SampleRequest(day, day);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var slots = AgilePeriodFixtures.ExpectedSlotsForDay(day);
        var consumption = slots
            .Select(s => Interval(s, consumptionKwh))
            .ToList();

        var allPositiveRates = OpenEndedFrom(day, positiveRatePence);
        var withNegativeRates = PerSlotRates(slots, positiveRatePence, negativeIndex: 0, negativeRatePence);
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 40m);

        var baseline = PeriodCostCalculator.Calculate(request, meter, consumption, allPositiveRates, standing);
        var withNegative = PeriodCostCalculator.Calculate(request, meter, consumption, withNegativeRates, standing);

        Assert.Equal(ReportOutcome.Complete, baseline.Outcome);
        Assert.Equal(ReportOutcome.Complete, withNegative.Outcome);
        Assert.NotNull(baseline.EnergyCostPounds);
        Assert.NotNull(withNegative.EnergyCostPounds);
        Assert.True(withNegative.EnergyCostPounds < baseline.EnergyCostPounds);
        Assert.Equal(baseline.StandingChargePounds, withNegative.StandingChargePounds);
    }

    private static AnalysisRequest SampleRequest(DateOnly start, DateOnly end) =>
        new("A-TEST", "1234567890123", "SAMPLE123", start, end);

    private static List<ConsumptionInterval> AllSlotConsumption(DateOnly start, DateOnly end, decimal kwh) =>
        ExpectedHalfHourSlots.Enumerate(start, end)
            .Select(s => Interval(s, kwh))
            .ToList();

    private static ConsumptionInterval Interval(DateTimeOffset start, decimal kwh) =>
        new()
        {
            IntervalStart = start,
            IntervalEnd = start.AddMinutes(30),
            Consumption = kwh,
        };

    private static List<TariffCharge> OpenEndedFrom(DateOnly fromDate, decimal valueIncVatPence) =>
    [
        AgilePeriodFixtures.UnitRate(valueIncVatPence, AnalysisPeriod.RangeStartInstant(fromDate)),
    ];

    private static List<TariffCharge> PerSlotRates(
        IReadOnlyList<DateTimeOffset> slots,
        decimal defaultRatePence,
        int negativeIndex,
        decimal negativeRatePence)
    {
        var rates = new List<TariffCharge>(slots.Count);
        for (var i = 0; i < slots.Count; i++)
        {
            var start = slots[i];
            var pence = i == negativeIndex ? negativeRatePence : defaultRatePence;
            rates.Add(AgilePeriodFixtures.UnitRate(pence, start, start.AddMinutes(30)));
        }

        return rates;
    }
}
