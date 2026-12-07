using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Pricing;
using Octopus.TariffAnalyser.Tests.TestData;
using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Tests.Pricing;

public sealed class ReportDateSelectionTests
{
    [Fact]
    public void Presets_Last7Days_EndsYesterdayNotToday()
    {
        var londonToday = new DateOnly(2024, 6, 15);
        var bounds = BuildBounds(londonToday, agreementStart: new DateOnly(2024, 1, 1));

        var presets = ReportDatePresetBuilder.Build(bounds);
        var last7 = presets.Single(p => p.Label == "Last 7 days");

        var expectedEnd = new DateOnly(2024, 6, 14);
        var expectedStart = new DateOnly(2024, 6, 8);
        Assert.Equal(expectedEnd, last7.End);
        Assert.Equal(expectedStart, last7.Start);
    }

    [Fact]
    public void Presets_Last7Days_OmittedWhenEndBeforeAgreementStart()
    {
        var londonToday = new DateOnly(2024, 6, 15);
        var bounds = BuildBounds(londonToday, agreementStart: new DateOnly(2024, 6, 15));

        var presets = ReportDatePresetBuilder.Build(bounds);

        Assert.DoesNotContain(presets, p => p.Label == "Last 7 days");
    }

    [Fact]
    public void Presets_Last7Days_ShortenedToAgreementStart()
    {
        var londonToday = new DateOnly(2024, 6, 15);
        var bounds = BuildBounds(londonToday, agreementStart: new DateOnly(2024, 6, 12));

        var presets = ReportDatePresetBuilder.Build(bounds);
        var last7 = presets.Single(p => p.Label == "Last 7 days");

        Assert.Equal(new DateOnly(2024, 6, 12), last7.Start);
        Assert.Equal(new DateOnly(2024, 6, 14), last7.End);
    }

    [Fact]
    public void Presets_Last30Days_IncludesTodayWhenFullyPublished()
    {
        var londonToday = new DateOnly(2024, 6, 15);
        var bounds = BuildBounds(londonToday, agreementStart: new DateOnly(2024, 1, 1));

        var presets = ReportDatePresetBuilder.Build(bounds);
        var last30 = presets.Single(p => p.Label == "Last 30 days");

        Assert.Equal(londonToday, last30.End);
    }

    [Fact]
    public void Bounds_LatestSelectableEnd_RespectsUnpublishedTail()
    {
        var londonToday = new DateOnly(2024, 6, 15);
        var rates = new Dictionary<DateOnly, bool>();
        for (var date = new DateOnly(2024, 6, 1); date <= londonToday; date = date.AddDays(1))
        {
            rates[date] = date < londonToday;
        }

        var meter = AgilePeriodFixtures.SampleImportMeter();
        var segments = AgileAgreementSegments.Build(meter);
        var bounds = new ReportDateBounds(meter, segments, rates, londonToday);

        Assert.Equal(new DateOnly(2024, 6, 14), bounds.LatestSelectableEnd);
        Assert.False(bounds.IsSelectable(londonToday));
        Assert.True(bounds.IsSelectable(new DateOnly(2024, 6, 14)));
    }

    private static ReportDateBounds BuildBounds(DateOnly londonToday, DateOnly agreementStart)
    {
        var meter = AgilePeriodFixtures.SampleImportMeter();
        var segmentEnd = londonToday;
        var rates = new Dictionary<DateOnly, bool>();
        for (var date = agreementStart; date <= segmentEnd; date = date.AddDays(1))
        {
            rates[date] = true;
        }

        var segments = new List<AgileAgreementDateSegment>
        {
            new(agreementStart, segmentEnd),
        };

        return new ReportDateBounds(meter, segments, rates, londonToday);
    }
}