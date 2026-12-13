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

    [Fact]
    public void ResolveSingleCoveringAgreement_SuccessorValidFromMatchesPredecessorValidTo_BoundaryDayBelongsToSuccessor()
    {
        var boundary = new DateOnly(2024, 5, 15);
        var predecessor = new TariffAgreement(
            AgilePeriodCalculatorTestSupport.AgileTariffCode,
            AgilePeriodCalculatorTestSupport.UkMidnight(new DateOnly(2024, 4, 1)),
            AgilePeriodCalculatorTestSupport.ExclusiveAgreementValidTo(boundary.AddDays(-1)),
            IsAgileImport: true);
        var successor = new TariffAgreement(
            AgilePeriodCalculatorTestSupport.AgileTariffCode,
            AgilePeriodCalculatorTestSupport.UkMidnight(boundary),
            AgilePeriodCalculatorTestSupport.ExclusiveAgreementValidTo(new DateOnly(2024, 6, 1)),
            IsAgileImport: true);

        var periodOnPredecessorLastDay = new AnalysisPeriod(boundary.AddDays(-1), boundary.AddDays(-1));
        var predecessorOnly = AgreementCoverage.ResolveSingleCoveringAgreement(
            [predecessor, successor],
            periodOnPredecessorLastDay);
        Assert.True(predecessorOnly.IsSuccess);

        var periodOnBoundary = new AnalysisPeriod(boundary, boundary);
        var successorOnly = AgreementCoverage.ResolveSingleCoveringAgreement(
            [predecessor, successor],
            periodOnBoundary);
        Assert.True(successorOnly.IsSuccess);
        Assert.Equal(successor.TariffCode, successorOnly.Value!.TariffCode);
    }

    private static TariffAgreement CreateAgreement(DateOnly validFrom, DateOnly? validTo)
    {
        var from = AgilePeriodCalculatorTestSupport.UkMidnight(validFrom);
        DateTimeOffset? to = validTo is { } end
            ? AgilePeriodCalculatorTestSupport.ExclusiveAgreementValidTo(end)
            : null;

        return new TariffAgreement(
            AgilePeriodCalculatorTestSupport.AgileTariffCode,
            from,
            to,
            IsAgileImport: true);
    }
}
