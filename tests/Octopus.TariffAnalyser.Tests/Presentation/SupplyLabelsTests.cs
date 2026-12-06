using Octopus.TariffAnalyser.Presentation;

namespace Octopus.TariffAnalyser.Tests.Presentation;

public class SupplyLabelsTests
{
    [Fact]
    public void FormatPropertySummary_omits_blanks()
    {
        Assert.Equal("1 High Street, Bristol, BS1 1AA", SupplyLabels.FormatPropertySummary("1 High Street", "Bristol", "BS1 1AA"));
        Assert.Null(SupplyLabels.FormatPropertySummary(null, null, null));
        Assert.Equal("SW1A 1AA", SupplyLabels.FormatPropertySummary(null, null, "SW1A 1AA"));
    }

    [Fact]
    public void FormatAccountChoice_includes_property_hint()
    {
        Assert.Equal("A-123", SupplyLabels.FormatAccountChoice("A-123", null));
        Assert.Equal("A-123 - 1 High Street, BS1 1AA", SupplyLabels.FormatAccountChoice("A-123", "1 High Street, BS1 1AA"));
    }

    [Fact]
    public void FormatMeterChoice_includes_property_hint()
    {
        Assert.Equal("ABC123 (1234567890123)", SupplyLabels.FormatMeterChoice("1234567890123", "ABC123", null, null, showFuelLabel: false));
        Assert.Equal(
            "ABC123 (1234567890123) - Electricity - Flat 2, SE1 2AA",
            SupplyLabels.FormatMeterChoice("1234567890123", "ABC123", "Electricity", "Flat 2, SE1 2AA", showFuelLabel: true));
    }
}
