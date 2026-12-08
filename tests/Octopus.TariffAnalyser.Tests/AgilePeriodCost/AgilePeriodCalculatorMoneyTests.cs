using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCalculatorMoneyTests
{
    private readonly AgilePeriodCalculator _calculator = new();

    [Fact]
    public void Calculate_EnergySumHalfPenceAbove_RoundsHalfAwayFromZeroUp()
    {
        var day = new DateOnly(2024, 3, 1);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        var first = AgilePeriodCalculatorTestSupport.UkMidnight(day);
        var second = first.AddMinutes(30);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, first, 1.00m);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, second, 1.00m);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-1)),
            readings,
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, 50.25m)],
            []);

        Assert.Equal(101, result.EnergyChargePence);
    }

    [Fact]
    public void Calculate_StandingSumHalfPenceAbove_RoundsHalfAwayFromZeroUp()
    {
        var start = new DateOnly(2024, 3, 1);
        var end = new DateOnly(2024, 3, 2);
        var period = new AnalysisPeriod(start, end);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(start.AddMonths(-1)),
            readings,
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, 0m)],
            [AgilePeriodCalculatorTestSupport.StandingChargeForPeriod(period, 50.25m)]);

        Assert.Equal(101, result.StandingChargePence);
        Assert.Equal(101, result.PeriodTotalPence);
    }

    [Fact]
    public void Calculate_NegativeEnergyTotal_IsMarkedCredit()
    {
        var day = new DateOnly(2024, 4, 5);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        AgilePeriodCalculatorTestSupport.SetConsumption(
            readings,
            AgilePeriodCalculatorTestSupport.UkMidnight(day),
            2.00m);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-1)),
            readings,
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, -50.25m)],
            []);

        Assert.Equal(-101, result.EnergyChargePence);
        Assert.True(result.IsCredit);
        Assert.Equal(-101, result.PeriodTotalPence);
    }
}
