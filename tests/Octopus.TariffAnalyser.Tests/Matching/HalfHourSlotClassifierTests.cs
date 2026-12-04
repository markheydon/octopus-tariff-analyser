using Octopus.TariffAnalyser.Matching;
using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Tests.Matching;

public sealed class HalfHourSlotClassifierTests
{
    [Fact]
    public void Classify_OneReadingOneRate_ReturnsPriced()
    {
        var result = HalfHourSlotClassifier.Classify(readingCount: 1, coveringRateCount: 1);

        Assert.Equal(SlotClassification.Priced, result);
        Assert.True(HalfHourSlotClassifier.IsPriced(result));
    }

    [Fact]
    public void Classify_ZeroReadingZeroRate_ReturnsUnmatched()
    {
        var result = HalfHourSlotClassifier.Classify(0, 0);

        Assert.Equal(SlotClassification.Unmatched, result);
    }

    [Fact]
    public void Classify_ReadingWithoutRate_ReturnsUnmatchedWithConsumption()
    {
        var result = HalfHourSlotClassifier.Classify(1, 0);

        Assert.Equal(SlotClassification.UnmatchedWithConsumption, result);
    }

    [Fact]
    public void Classify_RateWithoutReading_ReturnsUnmatchedWithRate()
    {
        var result = HalfHourSlotClassifier.Classify(0, 1);

        Assert.Equal(SlotClassification.UnmatchedWithRate, result);
    }

    [Fact]
    public void Classify_MultipleReadings_ReturnsAmbiguous()
    {
        var result = HalfHourSlotClassifier.Classify(2, 1);

        Assert.Equal(SlotClassification.UnmatchedAmbiguous, result);
    }

    [Fact]
    public void Classify_MultipleRates_ReturnsAmbiguous()
    {
        var result = HalfHourSlotClassifier.Classify(1, 2);

        Assert.Equal(SlotClassification.UnmatchedAmbiguous, result);
    }

    [Fact]
    public void Classify_ZeroConsumptionStillPricedWhenOneReadingAndOneRate()
    {
        var result = HalfHourSlotClassifier.Classify(1, 1);

        Assert.Equal(SlotClassification.Priced, result);
    }
}
