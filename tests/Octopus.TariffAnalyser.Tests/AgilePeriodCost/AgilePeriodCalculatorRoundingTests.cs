using Octopus.TariffAnalyser.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCalculatorRoundingTests
{
    private readonly AgilePeriodCalculator _calculator = new();

    [Fact]
    public void Calculate_RawKwh1005_RoundsHalfToEvenTo100()
    {
        var day = new DateOnly(2024, 1, 15);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        var interval = AgilePeriodCalculatorTestSupport.UkMidnight(day);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, interval, 1.005m);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-1)),
            readings,
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, 10m)],
            []);

        Assert.Equal(1.00m, result.IncludedKwh);
        Assert.Equal(10, result.EnergyChargePence);
    }

    [Fact]
    public void Calculate_RawKwh1015_RoundsHalfToEvenTo102()
    {
        var day = new DateOnly(2024, 1, 15);
        var period = AgilePeriodCalculatorTestSupport.SingleUkDay(day);
        var readings = AgilePeriodCalculatorTestSupport.AllZeroConsumption(period);
        var interval = AgilePeriodCalculatorTestSupport.UkMidnight(day);
        AgilePeriodCalculatorTestSupport.SetConsumption(readings, interval, 1.015m);

        var result = _calculator.Calculate(
            period,
            AgilePeriodCalculatorTestSupport.OpenAgileAgreement(day.AddMonths(-1)),
            readings,
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, 10m)],
            []);

        Assert.Equal(1.02m, result.IncludedKwh);
        Assert.Equal(10, result.EnergyChargePence);
    }

    [Fact]
    public void Calculate_Fr006_PerHalfEnergyChargeIsNotRoundedToPenny()
    {
        var day = new DateOnly(2024, 2, 10);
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
            [AgilePeriodCalculatorTestSupport.UnitRateForPeriod(period, 33.33m)],
            []);

        Assert.Equal(67, result.EnergyChargePence);
    }
}
