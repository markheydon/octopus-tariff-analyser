using Octopus.TariffAnalyser.Matching;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Presentation;
using Octopus.TariffAnalyser.Tests.TestData;
using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Tests.Presentation;

public sealed class ReportChartSeriesTests
{
    [Fact]
    public void BuildPeriodUnitRateView_CompleteTwoDayRange_OneRowPerDate()
    {
        var start = new DateOnly(2024, 6, 14);
        var end = new DateOnly(2024, 6, 15);
        var slots = BuildPricedSlots(start, end, 20m, 0.5m);

        var view = ReportChartSeries.BuildPeriodUnitRateView(start, end, slots, periodTotalPounds: 1m);

        Assert.NotNull(view);
        Assert.Equal(2, view.Rows.Count);
        Assert.Equal(start, view.Rows[0].Date);
        Assert.Equal(end, view.Rows[1].Date);
    }

    [Fact]
    public void BuildPeriodUnitRateView_DailyBarEqualsSumOfUnroundedPricedCharges()
    {
        var day = new DateOnly(2024, 6, 15);
        var slotStarts = ExpectedHalfHourSlots.EnumerateDay(day).ToList();
        var slots = new List<HalfHourSlot>();
        foreach (var slotStart in slotStarts)
        {
            slots.Add(new HalfHourSlot
            {
                LocalStart = slotStart,
                ConsumptionKwh = 0.5m,
                RoundedConsumptionKwh = 0.5m,
                UnitRateIncVatPence = 10m,
                Classification = SlotClassification.Priced,
            });
        }

        var view = ReportChartSeries.BuildPeriodUnitRateView(day, day, slots, 1m);

        Assert.NotNull(view);
        var expectedPounds = slotStarts.Count * (0.5m * 10m) / 100m;
        Assert.Equal(expectedPounds, view.Rows[0].UnroundedEnergyCostPounds);
    }

    [Fact]
    public void BuildPeriodUnitRateView_UnmatchedSlot_HasNullRatePoint()
    {
        var day = new DateOnly(2024, 6, 16);
        var slotStart = ExpectedHalfHourSlots.EnumerateDay(day).First();
        var slots = new List<HalfHourSlot>
        {
            new()
            {
                LocalStart = slotStart,
                ConsumptionKwh = 0.25m,
                RoundedConsumptionKwh = 0.25m,
                UnitRateIncVatPence = null,
                Classification = SlotClassification.UnmatchedWithConsumption,
            },
        };

        foreach (var other in ExpectedHalfHourSlots.EnumerateDay(day).Skip(1))
        {
            slots.Add(new HalfHourSlot
            {
                LocalStart = other,
                ConsumptionKwh = 0.1m,
                RoundedConsumptionKwh = 0.1m,
                UnitRateIncVatPence = 15m,
                Classification = SlotClassification.Priced,
            });
        }

        var view = ReportChartSeries.BuildPeriodUnitRateView(day, day, slots, 1m);

        Assert.NotNull(view);
        Assert.Contains(view.Rows[0].RatePoints, p => p.UnitRateIncVatPence is null);
    }

    [Fact]
    public void BuildPeriodUnitRateView_SpringForwardDay_OmitsMissingHalfHour()
    {
        var day = new DateOnly(2024, 3, 31);
        var slots = BuildPricedSlots(day, day, 12m, 0.1m);

        var view = ReportChartSeries.BuildPeriodUnitRateView(day, day, slots, 1m);

        Assert.NotNull(view);
        Assert.Equal(46, view.Rows[0].RatePoints.Count);
    }

    [Fact]
    public void BuildPeriodUnitRateView_NegativeRate_PreservedOnPoint()
    {
        var day = new DateOnly(2024, 6, 17);
        var slotStart = ExpectedHalfHourSlots.EnumerateDay(day).First();
        var slots = new List<HalfHourSlot>
        {
            new()
            {
                LocalStart = slotStart,
                ConsumptionKwh = 1m,
                RoundedConsumptionKwh = 1m,
                UnitRateIncVatPence = -5m,
                Classification = SlotClassification.Priced,
            },
        };

        var view = ReportChartSeries.BuildPeriodUnitRateView(day, day, slots, 0.5m);

        Assert.NotNull(view);
        Assert.Equal(-5m, view.Rows[0].RatePoints[0].UnitRateIncVatPence);
        Assert.True(view.SharedRateMinimumPence <= -5m);
    }

    [Fact]
    public void BuildPeriodUnitRateView_NoPeriodTotal_ReturnsNull()
    {
        var day = new DateOnly(2024, 6, 18);
        var slots = BuildPricedSlots(day, day, 18m, 0.2m);

        var view = ReportChartSeries.BuildPeriodUnitRateView(day, day, slots, periodTotalPounds: null);

        Assert.Null(view);
    }

    private static List<HalfHourSlot> BuildPricedSlots(DateOnly start, DateOnly end, decimal rate, decimal kwh)
    {
        var slots = new List<HalfHourSlot>();
        foreach (var slotStart in ExpectedHalfHourSlots.Enumerate(start, end))
        {
            slots.Add(new HalfHourSlot
            {
                LocalStart = slotStart,
                ConsumptionKwh = kwh,
                RoundedConsumptionKwh = kwh,
                UnitRateIncVatPence = rate,
                Classification = SlotClassification.Priced,
            });
        }

        return slots;
    }
}
