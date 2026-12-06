using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Money;
using Octopus.TariffAnalyser.Pricing;
using Octopus.TariffAnalyser.Tests.TestData;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Consumption;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Tests.Pricing;

public sealed class PeriodCostGapsAndRefusalTests
{
    [Fact]
    public void Calculate_OneMissingUnitRate_ReturnsIncompleteWithUnmatchedSlot()
    {
        var day = new DateOnly(2024, 6, 15);
        const int gapIndex = 12;
        var request = SampleRequest(day, day);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var slots = AgilePeriodFixtures.ExpectedSlotsForDay(day);
        var consumption = slots.Select(s => Interval(s, 0.25m)).ToList();
        var gapSlot = slots[gapIndex];
        var unitRates = OpenEndedFrom(day, 22m);
        unitRates.Add(AgilePeriodFixtures.UnitRate(23m, gapSlot, gapSlot.AddMinutes(30)));
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 44m);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        Assert.Equal(ReportOutcome.Incomplete, report.Outcome);
        Assert.Equal(PeriodCoverage.Incomplete, report.Coverage);
        Assert.Equal(1, report.UnmatchedCount);
        Assert.True(report.PricedConsumptionKwh > 0m);
        Assert.Equal(0.25m, report.UnpricedConsumptionKwh);
        Assert.NotNull(report.EnergyCostPounds);
        Assert.NotNull(report.StandingChargePounds);
        Assert.NotNull(report.PeriodTotalPounds);
    }

    [Fact]
    public void Calculate_UnmatchedConsumption_UsesHalfToEvenRoundedKwh()
    {
        var day = new DateOnly(2024, 6, 14);
        const int gapIndex = 5;
        const decimal rawKwh = 0.125m;
        var request = SampleRequest(day, day);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var slots = AgilePeriodFixtures.ExpectedSlotsForDay(day);
        var consumption = slots.Select(s => Interval(s, 0.25m)).ToList();
        var gapSlot = slots[gapIndex];
        consumption[gapIndex] = Interval(gapSlot, rawKwh);
        var unitRates = OpenEndedFrom(day, 22m);
        unitRates.Add(AgilePeriodFixtures.UnitRate(23m, gapSlot, gapSlot.AddMinutes(30)));
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 44m);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        var expectedUnpriced = ConsumptionRounding.RoundKwh(rawKwh);
        Assert.NotEqual(rawKwh, expectedUnpriced);
        Assert.Equal(expectedUnpriced, report.UnpricedConsumptionKwh);
    }

    [Fact]
    public void Calculate_AllSlotsUnmatched_ReturnsNoPricedHalfHourWithGapList()
    {
        var day = new DateOnly(2024, 6, 16);
        var request = SampleRequest(day, day);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var slots = AgilePeriodFixtures.ExpectedSlotsForDay(day);
        var consumption = slots.Select(s => Interval(s, 0.1m)).ToList();
        var unitRates = slots
            .SelectMany(s => new[]
            {
                AgilePeriodFixtures.UnitRate(20m, s, s.AddMinutes(30)),
                AgilePeriodFixtures.UnitRate(21m, s, s.AddMinutes(30)),
            })
            .ToList();
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 40m);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        Assert.Equal(ReportOutcome.NoPricedHalfHour, report.Outcome);
        Assert.Equal(slots.Count, report.UnmatchedCount);
        Assert.Null(report.PeriodTotalPounds);
        Assert.Null(report.EnergyCostPounds);
        Assert.Null(report.StandingChargePounds);
    }

    [Fact]
    public void Calculate_StandingChargeOnlyRefusal_ReturnsNoPricedHalfHourWithoutTotals()
    {
        var day = new DateOnly(2024, 6, 17);
        var request = SampleRequest(day, day);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var consumption = new List<ConsumptionInterval>();
        var unitRates = OpenEndedFrom(day, 19.5m);
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 55m);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        Assert.Equal(ReportOutcome.NoPricedHalfHour, report.Outcome);
        Assert.Equal(48, report.UnmatchedCount);
        Assert.Null(report.PeriodTotalPounds);
        Assert.Null(report.StandingChargePounds);
        Assert.Equal(0m, report.PricedConsumptionKwh);
    }

    [Fact]
    public void Calculate_UnpublishedEndDay_RefusesWithoutGapTable()
    {
        var start = new DateOnly(2024, 6, 14);
        var end = new DateOnly(2024, 6, 15);
        var request = SampleRequest(start, end);
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var consumption = AllSlotConsumption(start, end, 0.2m);
        var unitRates = new List<TariffCharge>
        {
            AgilePeriodFixtures.UnitRate(
                20m,
                AnalysisPeriod.RangeStartInstant(start),
                AnalysisPeriod.RangeEndExclusiveInstant(start)),
            AgilePeriodFixtures.UnitRate(
                20m,
                AnalysisPeriod.RangeStartInstant(end),
                AnalysisPeriod.RangeStartInstant(end).AddHours(6)),
        };
        var standing = OpenEndedFrom(new DateOnly(2024, 1, 1), 50m);

        var report = PeriodCostCalculator.Calculate(request, meter, consumption, unitRates, standing);

        Assert.Equal(ReportOutcome.UnpublishedRates, report.Outcome);
        Assert.NotNull(report.UnpublishedRates);
        Assert.False(report.UnpublishedRates.StartDateNotFullyPublished);
        Assert.Equal(start, report.UnpublishedRates.LatestFullyPublishedEndDate);
        Assert.Empty(report.UnmatchedSlots);
        Assert.Null(report.PeriodTotalPounds);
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
}
