using NSubstitute;
using NSubstitute.Core;
using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using Octopus.TariffAnalyser.Web.Components.AgilePeriodCost;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

public sealed class AgilePeriodCostPageCoordinatorTests
{
    private static readonly TimeSpan FastPreparationTimeout = TimeSpan.FromMilliseconds(50);

    private readonly IAgilePeriodCostService _service = Substitute.For<IAgilePeriodCostService>();
    private readonly IAnalysisPeriodPresets _presets = new AnalysisPeriodPresets();

    [Fact]
    public async Task InitializeAsync_ZeroAccounts_EntersAccountListMessageOnly()
    {
        _service.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Failure(new AgilePeriodCostError(
                AgilePeriodCostErrorKind.NoAccountsReturned,
                "No Octopus accounts were returned for your access. Check your access is set up to open your accounts and try again.",
                canRetry: true,
                retryStep: PreparationRetryStep.AccountList,
                useNeutralAccessWording: true)));

        var coordinator = new AgilePeriodCostPageCoordinator(_service, _presets);
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(UiSessionState.AccountListMessageOnly, coordinator.SessionState);
        Assert.Equal(AgilePeriodCostErrorKind.NoAccountsReturned, coordinator.FailureError!.Kind);
        Assert.Equal(PreparationRetryStep.AccountList, coordinator.FailureError.RetryStep);
        Assert.True(coordinator.FailureError.UseNeutralAccessWording);
    }

    [Fact]
    public async Task SelectAccountAsync_SoleEligibleImportMeter_AwaitsCostTriggerWithoutGetPeriodCost()
    {
        const string account = "A-Sycamore";
        const string meter = "1610019015338";
        var defaultPeriod = new AnalysisPeriod(new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 30));
        _service.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Success([
                new AccountSummary(account, "152 Sycamore Court"),
                new AccountSummary("A-Other", "Other address"),
            ]));
        _service.GetMetersAsync(account, Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<MeterSummary>>.Success([
                new MeterSummary(meter, "Electricity import", "152 SYCAMORE COURT", true, true, null),
            ]));
        _service.GetDefaultPeriodAsync(account, meter, Arg.Any<CancellationToken>())
            .Returns(Result<AnalysisPeriod>.Success(defaultPeriod));

        var coordinator = new AgilePeriodCostPageCoordinator(_service, _presets);
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);
        await coordinator.SelectAccountAsync(account, TestContext.Current.CancellationToken);

        Assert.Equal(meter, coordinator.SelectedMeterPointIdentifier);
        Assert.Equal(UiSessionState.AwaitingCostTrigger, coordinator.SessionState);
        Assert.Equal(defaultPeriod.StartDate, coordinator.PeriodStart);
        Assert.Equal(defaultPeriod.EndDate, coordinator.PeriodEnd);
        await _service.DidNotReceive().GetPeriodCostAsync(Arg.Any<AgilePeriodCostRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SelectMeterAsync_DoesNotCallGetPeriodCost()
    {
        const string account = "A-1";
        const string meter = "M-1";
        SetupTwoMeterAccount(account, meter, "M-2");
        _service.GetDefaultPeriodAsync(account, meter, Arg.Any<CancellationToken>())
            .Returns(Result<AnalysisPeriod>.Success(new AnalysisPeriod(new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 15))));

        var coordinator = new AgilePeriodCostPageCoordinator(_service, _presets);
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);
        await coordinator.SelectMeterAsync(meter, TestContext.Current.CancellationToken);

        Assert.Equal(UiSessionState.AwaitingCostTrigger, coordinator.SessionState);
        await _service.DidNotReceive().GetPeriodCostAsync(Arg.Any<AgilePeriodCostRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CommitPeriodRangeAsync_ClearsPriorResultBeforeLoading()
    {
        const string account = "A-1";
        const string meter = "M-1";
        SetupTwoMeterAccount(account, meter, "M-2");
        var period = new AnalysisPeriod(new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 15));
        _service.GetDefaultPeriodAsync(account, meter, Arg.Any<CancellationToken>())
            .Returns(Result<AnalysisPeriod>.Success(period));
        var firstResult = CreateMinimalResult();
        var secondResult = CreateMinimalResult(energyChargePence: 99);
        _service.GetPeriodCostAsync(Arg.Any<AgilePeriodCostRequest>(), Arg.Any<CancellationToken>())
            .Returns(
                Result<PeriodCostResult>.Success(firstResult),
                Result<PeriodCostResult>.Success(secondResult));

        var coordinator = new AgilePeriodCostPageCoordinator(_service, _presets);
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);
        await coordinator.SelectMeterAsync(meter, TestContext.Current.CancellationToken);
        await coordinator.CommitPeriodRangeAsync(period.StartDate, period.EndDate, TestContext.Current.CancellationToken);
        Assert.Equal(UiSessionState.PeriodCostReady, coordinator.SessionState);
        Assert.Equal(firstResult, coordinator.PeriodCost);

        var observedCleared = false;
        coordinator.StateChanged += () =>
        {
            if (coordinator.SessionState == UiSessionState.LoadingPeriodCost && coordinator.PeriodCost is null)
            {
                observedCleared = true;
            }
        };

        await coordinator.CommitPeriodRangeAsync(period.StartDate, period.EndDate, TestContext.Current.CancellationToken);
        Assert.True(observedCleared);
        Assert.Equal(secondResult.EnergyChargePence, coordinator.PeriodCost!.EnergyChargePence);
    }

    [Fact]
    public async Task InitializeAsync_AccountListTimeout_MapsPreparationTimedOutForAccountList()
    {
        _service.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(HangUntilCancelled<IReadOnlyList<AccountSummary>>);

        var coordinator = CreateCoordinatorWithFastTimeout();
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(UiSessionState.AccountListMessageOnly, coordinator.SessionState);
        AssertPreparationTimedOut(coordinator.FailureError, PreparationRetryStep.AccountList);
    }

    [Fact]
    public async Task InitializeAsync_MeterListTimeout_MapsPreparationTimedOutForMeterList()
    {
        const string account = "A-1";
        _service.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Success([new AccountSummary(account, "1 Road")]));
        _service.GetMetersAsync(account, Arg.Any<CancellationToken>())
            .Returns(HangUntilCancelled<IReadOnlyList<MeterSummary>>);

        var coordinator = CreateCoordinatorWithFastTimeout();
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(UiSessionState.MeterListFailed, coordinator.SessionState);
        AssertPreparationTimedOut(coordinator.FailureError, PreparationRetryStep.MeterList);
    }

    [Fact]
    public async Task CommitPeriodRangeAsync_PeriodCostTimeout_MapsPreparationTimedOutForPeriodCost()
    {
        const string account = "A-1";
        const string meter = "M-1";
        SetupTwoMeterAccount(account, meter, "M-2");
        var period = new AnalysisPeriod(new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 15));
        _service.GetDefaultPeriodAsync(account, meter, Arg.Any<CancellationToken>())
            .Returns(Result<AnalysisPeriod>.Success(period));
        _service.GetPeriodCostAsync(Arg.Any<AgilePeriodCostRequest>(), Arg.Any<CancellationToken>())
            .Returns(HangUntilCancelled<PeriodCostResult>);

        var coordinator = CreateCoordinatorWithFastTimeout();
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);
        await coordinator.SelectMeterAsync(meter, TestContext.Current.CancellationToken);
        await coordinator.CommitPeriodRangeAsync(period.StartDate, period.EndDate, TestContext.Current.CancellationToken);

        Assert.Equal(UiSessionState.PeriodCostRetryableFailure, coordinator.SessionState);
        AssertPreparationTimedOut(coordinator.FailureError, PreparationRetryStep.PeriodCost);
    }

    [Fact]
    public async Task CommitPeriodRangeAsync_SupersedesInFlightCost_DoesNotThrowAndKeepsLatestResult()
    {
        const string account = "A-1";
        const string meter = "M-1";
        SetupTwoMeterAccount(account, meter, "M-2");
        var firstPeriod = new AnalysisPeriod(new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 15));
        var secondPeriod = new AnalysisPeriod(new DateOnly(2024, 7, 1), new DateOnly(2024, 7, 15));
        _service.GetDefaultPeriodAsync(account, meter, Arg.Any<CancellationToken>())
            .Returns(Result<AnalysisPeriod>.Success(firstPeriod));

        var callCount = 0;
        var secondResult = CreateMinimalResult(energyChargePence: 77);
        _service.GetPeriodCostAsync(Arg.Any<AgilePeriodCostRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                callCount++;
                if (callCount == 1)
                {
                    return HangUntilCancelled<PeriodCostResult>(callInfo);
                }

                return Task.FromResult(Result<PeriodCostResult>.Success(secondResult));
            });

        var coordinator = new AgilePeriodCostPageCoordinator(_service, _presets);
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);
        await coordinator.SelectMeterAsync(meter, TestContext.Current.CancellationToken);

        var first = coordinator.CommitPeriodRangeAsync(
            firstPeriod.StartDate,
            firstPeriod.EndDate,
            TestContext.Current.CancellationToken);
        await coordinator.CommitPeriodRangeAsync(
            secondPeriod.StartDate,
            secondPeriod.EndDate,
            TestContext.Current.CancellationToken);
        await first;

        Assert.Equal(UiSessionState.PeriodCostReady, coordinator.SessionState);
        Assert.Equal(77, coordinator.PeriodCost!.EnergyChargePence);
    }

    [Fact]
    public async Task RetryAsync_MeterListFailure_OnlyReloadsMeters()
    {
        const string account = "A-1";
        _service.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Success([new AccountSummary(account, "1 Road")]));
        _service.GetMetersAsync(account, Arg.Any<CancellationToken>())
            .Returns(
                Result<IReadOnlyList<MeterSummary>>.Failure(new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.SupplierUnavailable,
                    "Unavailable",
                    canRetry: true,
                    retryStep: PreparationRetryStep.MeterList)),
                Result<IReadOnlyList<MeterSummary>>.Success([
                    new MeterSummary("M-1", "Electricity import", "1 Road", true, true, null),
                    new MeterSummary("M-2", "Electricity import", "2 Road", true, true, null),
                ]));

        var coordinator = new AgilePeriodCostPageCoordinator(_service, _presets);
        await coordinator.InitializeAsync(TestContext.Current.CancellationToken);
        Assert.Equal(UiSessionState.MeterListFailed, coordinator.SessionState);

        await coordinator.RetryAsync(TestContext.Current.CancellationToken);
        Assert.Equal(UiSessionState.SelectorsIdle, coordinator.SessionState);
        await _service.Received(1).GetAccountsAsync(Arg.Any<CancellationToken>());
        await _service.Received(2).GetMetersAsync(account, Arg.Any<CancellationToken>());
    }

    private AgilePeriodCostPageCoordinator CreateCoordinatorWithFastTimeout() =>
        new(_service, _presets, FastPreparationTimeout);

    private static Task<Result<T>> HangUntilCancelled<T>(CallInfo callInfo)
    {
        var cancellationToken = callInfo.Arg<CancellationToken>();
        return HangUntilCancelledAsync<T>(cancellationToken);
    }

    private static async Task<Result<T>> HangUntilCancelledAsync<T>(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
        throw new InvalidOperationException("HangUntilCancelled should have been cancelled.");
    }

    private static void AssertPreparationTimedOut(AgilePeriodCostError? error, PreparationRetryStep expectedStep)
    {
        Assert.NotNull(error);
        Assert.Equal(AgilePeriodCostErrorKind.PreparationTimedOut, error.Kind);
        Assert.Equal(expectedStep, error.RetryStep);
        Assert.True(error.CanRetry);
    }

    private void SetupTwoMeterAccount(string account, string meter1, string meter2)
    {
        _service.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<AccountSummary>>.Success([new AccountSummary(account, "1 Road")]));
        _service.GetMetersAsync(account, Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<MeterSummary>>.Success([
                new MeterSummary(meter1, "Electricity import", "1 Road", true, true, null),
                new MeterSummary(meter2, "Electricity import", "2 Road", true, true, null),
            ]));
    }

    private static PeriodCostResult CreateMinimalResult(int energyChargePence = 10) =>
        new(
            new GapSummary(0, null, []),
            new GapSummary(0, null, []),
            matchedHalfHourCount: 1,
            energyChargePence,
            standingChargePence: 0,
            periodTotalPence: energyChargePence,
            includedKwh: 1m,
            effectiveAverageRatePencePerKwh: 10m,
            isIncomplete: false,
            isCredit: false,
            dailyEnergyCostPence: new Dictionary<DateOnly, int> { [new DateOnly(2024, 6, 1)] = energyChargePence },
            dailyIncludedKwh: new Dictionary<DateOnly, decimal> { [new DateOnly(2024, 6, 1)] = 1m },
            showEndDateUpdatingNote: false);
}
