using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Pricing;
using Octopus.TariffAnalyser.Tests.TestData;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Tests.Pricing;

public sealed class AgilePeriodDateWindowTests
{
    [Fact]
    public void TryBuildLastSevenDaysRange_EndsOnYesterdayWhenPublishedThroughToday()
    {
        var agreementStart = EuropeLondonCalendar.Today.AddYears(-2);
        var agreementMax = EuropeLondonCalendar.Today.AddYears(1);
        var latestPublished = EuropeLondonCalendar.Today;

        var range = AgilePeriodDateWindow.TryBuildLastSevenDaysRange(agreementStart, agreementMax, latestPublished);

        Assert.NotNull(range);
        Assert.Equal(EuropeLondonCalendar.Yesterday, range.Value.End);
        Assert.Equal(EuropeLondonCalendar.Yesterday.AddDays(-6), range.Value.Start);
    }

    [Fact]
    public void TryBuildLastSevenDaysRange_TrimsWhenLatestPublishedBeforeYesterday()
    {
        var agreementStart = EuropeLondonCalendar.Today.AddYears(-2);
        var agreementMax = EuropeLondonCalendar.Today.AddYears(1);
        var latestPublished = EuropeLondonCalendar.Today.AddDays(-3);

        var range = AgilePeriodDateWindow.TryBuildLastSevenDaysRange(agreementStart, agreementMax, latestPublished);

        Assert.NotNull(range);
        Assert.Equal(latestPublished, range.Value.End);
    }

    [Fact]
    public void TryBuildLastSevenDaysRange_ReturnsNullWhenEndBeforeAgreementStart()
    {
        var agreementStart = EuropeLondonCalendar.Today;
        var agreementMax = EuropeLondonCalendar.Today.AddDays(30);
        DateOnly? latestPublished = EuropeLondonCalendar.Today.AddDays(-2);

        var range = AgilePeriodDateWindow.TryBuildLastSevenDaysRange(agreementStart, agreementMax, latestPublished);

        Assert.Null(range);
    }

    [Fact]
    public void TryBuildLastSevenDaysRange_ShortensStartAtAgreementStart()
    {
        var agreementStart = EuropeLondonCalendar.Yesterday.AddDays(-2);
        var agreementMax = EuropeLondonCalendar.Today.AddDays(30);
        var latestPublished = EuropeLondonCalendar.Today;

        var range = AgilePeriodDateWindow.TryBuildLastSevenDaysRange(agreementStart, agreementMax, latestPublished);

        Assert.NotNull(range);
        Assert.Equal(agreementStart, range.Value.Start);
    }

    [Fact]
    public void TryClampRangeToSingleAgreement_ShortensEndAtTariffBoundary()
    {
        var firstCode = TariffCode.Parse("E-1R-AGILE-FLEX-22-11-25-C");
        var secondCode = TariffCode.Parse("E-1R-AGILE-FLEX-24-01-25-C");
        var boundary = new DateOnly(2024, 6, 14);
        var secondStart = new DateOnly(2024, 6, 15);
        var agreements = new[]
        {
            new MeterAgreement(
                firstCode.ToString(),
                firstCode,
                AnalysisPeriod.RangeStartInstant(boundary.AddDays(-30)),
                AnalysisPeriod.RangeEndExclusiveInstant(boundary)),
            new MeterAgreement(
                secondCode.ToString(),
                secondCode,
                AnalysisPeriod.RangeStartInstant(secondStart),
                null),
        };
        var meter = new ImportMeter("123", "SERIAL", agreements);
        var minDate = boundary.AddDays(-6);
        var maxDate = secondStart;

        var clamped = AgilePeriodDateWindow.TryClampRangeToSingleAgreement(
            meter,
            boundary.AddDays(-6),
            secondStart,
            minDate,
            maxDate);

        Assert.NotNull(clamped);
        Assert.Equal(boundary.AddDays(-6), clamped.Value.Start);
        Assert.Equal(boundary, clamped.Value.End);
        Assert.True(AgilePeriodDateWindow.RangeWithinSingleAgileAgreement(meter, clamped.Value.Start, clamped.Value.End));
    }

    [Fact]
    public void GetPresetEndIncludingTodayWhenPublished_UsesTodayWhenFullyPublished()
    {
        var meter = MeterWithAgileThrough(EuropeLondonCalendar.Today);
        var latestPublished = EuropeLondonCalendar.Today;

        var end = AgilePeriodDateWindow.GetPresetEndIncludingTodayWhenPublished(meter, latestPublished);

        Assert.Equal(EuropeLondonCalendar.Today, end);
    }

    [Fact]
    public void BuildMergedAgreementDaysForScan_AppliesRatesPerSequentialAgreement()
    {
        var firstCode = TariffCode.Parse("E-1R-AGILE-FLEX-22-11-25-C");
        var secondCode = TariffCode.Parse("E-1R-AGILE-FLEX-24-01-25-C");
        var firstEnd = new DateOnly(2024, 6, 14);
        var secondStart = new DateOnly(2024, 6, 15);
        var agreements = new[]
        {
            new MeterAgreement(
                firstCode.ToString(),
                firstCode,
                AnalysisPeriod.RangeStartInstant(firstEnd.AddDays(-30)),
                AnalysisPeriod.RangeEndExclusiveInstant(firstEnd)),
            new MeterAgreement(
                secondCode.ToString(),
                secondCode,
                AnalysisPeriod.RangeStartInstant(secondStart),
                null),
        };
        var meter = new ImportMeter("123", "SERIAL", agreements);
        var standingFrom = AnalysisPeriod.RangeStartInstant(new DateOnly(2024, 1, 1));
        var firstRates = new AgilePeriodDateWindow.TariffChargeSets(
            [
                AgilePeriodFixtures.UnitRate(
                    20m,
                    AnalysisPeriod.RangeStartInstant(firstEnd.AddDays(-7)),
                    AnalysisPeriod.RangeEndExclusiveInstant(firstEnd)),
            ],
            [AgilePeriodFixtures.StandingCharge(44m, standingFrom)]);
        var secondRates = new AgilePeriodDateWindow.TariffChargeSets(
            [AgilePeriodFixtures.UnitRate(21m, AnalysisPeriod.RangeStartInstant(secondStart))],
            [AgilePeriodFixtures.StandingCharge(45m, standingFrom)]);
        var ratesByTariff = new Dictionary<string, AgilePeriodDateWindow.TariffChargeSets>
        {
            [firstCode.ToString()] = firstRates,
            [secondCode.ToString()] = secondRates,
        };

        var merged = AgilePeriodDateWindow.BuildMergedAgreementDaysForScan(
            meter,
            firstEnd,
            secondStart,
            ratesByTariff);
        var firstTariffOnly = AgreementDayBuilder.Build(
            firstEnd,
            secondStart,
            firstRates.UnitRates,
            firstRates.StandingCharges);

        Assert.Equal(2, merged.Count);
        Assert.True(merged[0].RatesComplete);
        Assert.True(merged[1].RatesComplete);
        Assert.True(firstTariffOnly[0].RatesComplete);
        Assert.False(firstTariffOnly[1].RatesComplete);
    }

    [Fact]
    public void GetPresetEndIncludingTodayWhenPublished_UsesLatestPublishedWhenTodayNotPublished()
    {
        var meter = MeterWithAgileThrough(EuropeLondonCalendar.Today);
        var latestPublished = EuropeLondonCalendar.Today.AddDays(-1);

        var end = AgilePeriodDateWindow.GetPresetEndIncludingTodayWhenPublished(meter, latestPublished);

        Assert.Equal(latestPublished, end);
    }

    private static ImportMeter MeterWithAgileThrough(DateOnly agreementEnd)
    {
        var agileCode = TariffCode.Parse("E-1R-AGILE-FLEX-22-11-25-C");
        var start = EuropeLondonCalendar.Today.AddYears(-1);
        var agreement = new MeterAgreement(
            agileCode.ToString(),
            agileCode,
            AnalysisPeriod.RangeStartInstant(start),
            AnalysisPeriod.RangeEndExclusiveInstant(agreementEnd));
        return new ImportMeter("123", "SERIAL", [agreement]);
    }
}
