using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgreementCoverageTests
{
    [Fact]
    public void ResolveSingleCoveringAgreement_TwoOverlappingAgreements_InBstSummer_ReturnsAgreementOverlap()
    {
        var period = new AnalysisPeriod(new DateOnly(2024, 7, 10), new DateOnly(2024, 7, 20));
        var agreements = new List<TariffAgreement>
        {
            CreateAgreement(new DateOnly(2024, 7, 1), new DateOnly(2024, 7, 15)),
            CreateAgreement(new DateOnly(2024, 7, 12), new DateOnly(2024, 8, 1)),
        };

        var result = AgreementCoverage.ResolveSingleCoveringAgreement(agreements, period);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AgreementOverlap, result.Error!.Kind);
    }

    [Fact]
    public void ResolveSingleCoveringAgreement_TwoOverlappingAgreements_ReturnsAgreementOverlapWithoutTotals()
    {
        var period = new AnalysisPeriod(new DateOnly(2024, 1, 10), new DateOnly(2024, 1, 20));
        var agreements = new List<TariffAgreement>
        {
            CreateAgreement(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 15)),
            CreateAgreement(new DateOnly(2024, 1, 12), new DateOnly(2024, 2, 1)),
        };

        var result = AgreementCoverage.ResolveSingleCoveringAgreement(agreements, period);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AgreementOverlap, result.Error!.Kind);
    }

    [Fact]
    public void ResolveSingleCoveringAgreement_PeriodExtendsBeyondAgreement_ReturnsAgreementOverlap()
    {
        var period = new AnalysisPeriod(new DateOnly(2024, 3, 1), new DateOnly(2024, 3, 31));
        var agreements = new List<TariffAgreement>
        {
            CreateAgreement(new DateOnly(2024, 3, 1), new DateOnly(2024, 3, 20)),
        };

        var result = AgreementCoverage.ResolveSingleCoveringAgreement(agreements, period);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AgreementOverlap, result.Error!.Kind);
    }

    [Fact]
    public void ResolveSingleCoveringAgreement_SingleAgileCover_ReturnsAgreement()
    {
        var period = new AnalysisPeriod(new DateOnly(2024, 4, 1), new DateOnly(2024, 4, 7));
        var agreement = CreateAgreement(new DateOnly(2024, 1, 1), null);
        var result = AgreementCoverage.ResolveSingleCoveringAgreement([agreement], period);

        Assert.True(result.IsSuccess);
        Assert.Equal(agreement.TariffCode, result.Value!.TariffCode);
    }

    private static TariffAgreement CreateAgreement(DateOnly validFrom, DateOnly? validTo)
    {
        var from = OctopusEnergyTime.AssumeEuropeLondon(
            DateTime.SpecifyKind(validFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified));
        DateTimeOffset? to = validTo is { } end
            ? OctopusEnergyTime.AssumeEuropeLondon(
                DateTime.SpecifyKind(end.ToDateTime(new TimeOnly(23, 59, 59)), DateTimeKind.Unspecified))
            : null;

        return new TariffAgreement(
            AgilePeriodCalculatorTestSupport.AgileTariffCode,
            from,
            to,
            IsAgileImport: true);
    }
}
