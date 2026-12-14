using NSubstitute;
using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using Octopus.TariffAnalyser.Octopus;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCostServiceValidationTests
{
    [Fact]
    public async Task GetDefaultPeriodAsync_BeforeAccountLoad_ReturnsAccessDenied()
    {
        var integration = Substitute.For<IOctopusEnergyIntegration>();
        var service = new AgilePeriodCostService(integration, Substitute.For<IAgilePeriodCalculator>(), new AnalysisPeriodPresets());

        var result = await service.GetDefaultPeriodAsync("A-1", "MPAN-1", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AccessDenied, result.Error!.Kind);
        await integration.DidNotReceive().GetElectricityMeterAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPeriodCostAsync_BeforeAccountLoad_ReturnsAccessDenied()
    {
        var integration = Substitute.For<IOctopusEnergyIntegration>();
        var calculator = Substitute.For<IAgilePeriodCalculator>();
        var presets = new AnalysisPeriodPresets();
        var service = new AgilePeriodCostService(integration, calculator, presets);

        var request = new AgilePeriodCostRequest(
            "A-1",
            "1234567890123",
            new DateOnly(2024, 1, 1),
            new DateOnly(2024, 1, 7));

        var result = await service.GetPeriodCostAsync(request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AccessDenied, result.Error!.Kind);
        Assert.Equal(PreparationRetryStep.AccountList, result.Error.RetryStep);
        await integration.DidNotReceive().GetElectricityMeterAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPeriodCostAsync_AccountNotOnAllowList_ReturnsAccessDenied()
    {
        var integration = Substitute.For<IOctopusEnergyIntegration>();
        var calculator = Substitute.For<IAgilePeriodCalculator>();
        var presets = new AnalysisPeriodPresets();
        var service = new AgilePeriodCostService(integration, calculator, presets);

        integration.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Success(
                [new AccountSummary("A-ALLOWED", "1 Test Street")]));

        await service.GetAccountsAsync(CancellationToken.None);

        var request = new AgilePeriodCostRequest(
            "A-OTHER",
            "1234567890123",
            new DateOnly(2024, 1, 1),
            new DateOnly(2024, 1, 7));

        var result = await service.GetPeriodCostAsync(request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.AccessDenied, result.Error!.Kind);
        await integration.DidNotReceive().GetElectricityMeterAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPeriodCostAsync_MeterNotOnAllowList_ReturnsWrongMeterKind()
    {
        var integration = Substitute.For<IOctopusEnergyIntegration>();
        var calculator = Substitute.For<IAgilePeriodCalculator>();
        var presets = new AnalysisPeriodPresets();
        var service = new AgilePeriodCostService(integration, calculator, presets);

        integration.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Success(
                [new AccountSummary("A-1", "1 Test Street")]));
        integration.GetMetersAsync("A-1", Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<MeterSummary>>.Success(
                [new MeterSummary("MPAN-OK", "Electricity import", "1 Test Street", true, true, null)]));

        await service.GetAccountsAsync(CancellationToken.None);
        await service.GetMetersAsync("A-1", CancellationToken.None);

        var ukYesterday = AgilePeriodCalculatorTestSupport.UkYesterday();
        var request = new AgilePeriodCostRequest(
            "A-1",
            "MPAN-OTHER",
            ukYesterday.AddDays(-6),
            ukYesterday);

        var result = await service.GetPeriodCostAsync(request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AgilePeriodCostErrorKind.WrongMeterKind, result.Error!.Kind);
        await integration.DidNotReceive().GetElectricityMeterAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
