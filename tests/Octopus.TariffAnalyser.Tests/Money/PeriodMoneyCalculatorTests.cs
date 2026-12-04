using Octopus.TariffAnalyser.Money;

namespace Octopus.TariffAnalyser.Tests.Money;

public sealed class PeriodMoneyCalculatorTests
{
    [Theory]
    [InlineData(0.125, 0.12)]
    [InlineData(0.135, 0.14)]
    [InlineData(0.145, 0.14)]
    [InlineData(1.005, 1.00)]
    [InlineData(1.015, 1.02)]
    public void ConsumptionRounding_RoundKwh_HalfToEven(decimal input, decimal expected) =>
        Assert.Equal(expected, ConsumptionRounding.RoundKwh(input));

    [Fact]
    public void RoundEnergyCostPence_SumsUnroundedThenRoundsOnce()
    {
        var total = PeriodMoneyCalculator.RoundEnergyCostPence([12.4m, 12.4m]);

        Assert.Equal(25m, total);
    }

    [Fact]
    public void RoundStandingChargePence_SumsDailyThenRoundsOnce()
    {
        var total = PeriodMoneyCalculator.RoundStandingChargePence([45.5m, 45.5m]);

        Assert.Equal(91m, total);
    }

    [Fact]
    public void PeriodTotalPounds_NoFurtherRoundingAfterComponentPennyRounding()
    {
        var energy = 1234m;
        var standing = 456m;
        var total = PeriodMoneyCalculator.PeriodTotalPounds(energy, standing);

        Assert.Equal(12.34m + 4.56m, total);
    }

    [Fact]
    public void UnroundedSlotChargePence_MultiplesRoundedConsumptionByRate()
    {
        var charge = PeriodMoneyCalculator.UnroundedSlotChargePence(0.12m, 25.5m);

        Assert.Equal(3.06m, charge);
    }

    [Fact]
    public void EffectiveAverageUnitRate_ZeroPricedConsumption_ReturnsNull()
    {
        var rate = EffectiveAverageUnitRate.Compute(100m, 0m);

        Assert.Null(rate);
    }

    [Fact]
    public void EffectiveAverageUnitRate_DividesRoundedEnergyByPricedKwh()
    {
        var rate = EffectiveAverageUnitRate.Compute(250m, 10m);

        Assert.Equal(25.00m, rate);
    }

    [Fact]
    public void EffectiveAverageUnitRate_HalfToEvenAtTwoDecimalPlaces()
    {
        var rate = EffectiveAverageUnitRate.Compute(100m, 3m);

        Assert.Equal(33.33m, rate);
    }
}
