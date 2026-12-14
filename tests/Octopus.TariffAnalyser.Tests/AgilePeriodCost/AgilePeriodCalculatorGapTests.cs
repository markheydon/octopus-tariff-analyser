using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCalculatorGapTests
{
    private readonly AgilePeriodCalculator _calculator = new();

    [Fact]
    public void Calculate_NoPublishedRateAndMissingReadings_AreSeparateSummaries()
    {
        var day = new DateOnly(2024, 5, 12);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var scheduled = UkHalfHourSchedule.EnumerateHalfHourStarts(period);
        var withRate = scheduled[5];
        var noRate = scheduled[6];
        var missing = scheduled[7];
        var dayEnd = AgilePeriodCalculatorTestSupport.UkMidnight(day.AddDays(1));

        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, withRate, 1.0m);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, noRate, 2.25m);
        readings[readings.FindIndex(r => r.IntervalStart == missing)] =
            new HalfHourConsumption(missing, null, 0m);

        var unitRates = new List<TariffChargeRecord>
        {
            new(20m, AgilePeriodCalculatorTestSupport.UkMidnight(day), noRate),
            new(20m, noRate.AddMinutes(30), dayEnd),
        };

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-1)),
            readings,
            unitRates,
            []);

        Assert.Equal(1, result.NoPublishedRate.HalfHourCount);
        Assert.Equal(1, result.MissingReadings.HalfHourCount);
        Assert.Equal(2.25m, result.NoPublishedRate.CombinedExcludedKwh);
        Assert.Null(result.MissingReadings.CombinedExcludedKwh);
        Assert.True(result.IsIncomplete);
    }

    [Fact]
    public void Calculate_CombinedExcludedKwh_RoundsDisplayToTwoDecimalsHalfAwayFromZero()
    {
        var day = new DateOnly(2024, 5, 13);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var scheduled = UkHalfHourSchedule.EnumerateHalfHourStarts(period);
        var excludedA = scheduled[1];
        var excludedB = scheduled[2];
        var dayEnd = AgilePeriodCalculatorTestSupport.UkMidnight(day.AddDays(1));

        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, excludedA, 1.004m);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, excludedB, 1.005m);

        var unitRates = new List<TariffChargeRecord>
        {
            new(10m, AgilePeriodCalculatorTestSupport.UkMidnight(day), excludedA),
            new(10m, excludedB.AddMinutes(30), dayEnd),
        };

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-1)),
            readings,
            unitRates,
            []);

        Assert.Equal(2.01m, result.NoPublishedRate.CombinedExcludedKwh);
    }
}
