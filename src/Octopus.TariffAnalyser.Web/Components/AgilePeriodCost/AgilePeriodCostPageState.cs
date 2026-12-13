using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;

namespace Octopus.TariffAnalyser.Web.Components.AgilePeriodCost;

/// <summary>
/// Blazor session states for the Agile period cost screen (FR-023).
/// </summary>
public enum UiSessionState
{
    /// <summary>First visit or account list reload.</summary>
    LoadingAccountList,

    /// <summary>Account list ended retryably (zero accounts, timeout, access).</summary>
    AccountListMessageOnly,

    /// <summary>At least one account; no cost in flight.</summary>
    SelectorsIdle,

    /// <summary>Meter list for the selected account.</summary>
    LoadingMeters,

    /// <summary>Retryable meter list failure.</summary>
    MeterListFailed,

    /// <summary>Eligible meter chosen; FR-003 dates shown; awaiting explicit cost trigger.</summary>
    AwaitingCostTrigger,

    /// <summary>Period cost preparation in progress.</summary>
    LoadingPeriodCost,

    /// <summary>Period cost succeeded.</summary>
    PeriodCostReady,

    /// <summary>Blocking explanation without retry (overlap, validation, wrong meter).</summary>
    PeriodCostBlocking,

    /// <summary>Retryable period cost failure.</summary>
    PeriodCostRetryableFailure,
}

/// <summary>
/// Coordinates multi-step loading for the Agile period cost page (FR-023, SC-006).
/// </summary>
public sealed class AgilePeriodCostPageCoordinator : IAsyncDisposable
{
    private static readonly TimeSpan DefaultPreparationTimeout = TimeSpan.FromSeconds(30);

    private readonly IAgilePeriodCostService _service;
    private readonly IAnalysisPeriodPresets _presets;
    private readonly TimeSpan _preparationTimeout;
    private CancellationTokenSource? _loadCts;
    private int _loadGeneration;

    public AgilePeriodCostPageCoordinator(
        IAgilePeriodCostService service,
        IAnalysisPeriodPresets presets,
        TimeSpan? preparationTimeout = null)
    {
        _service = service;
        _presets = presets;
        _preparationTimeout = preparationTimeout ?? DefaultPreparationTimeout;
    }

    public UiSessionState SessionState { get; private set; } = UiSessionState.LoadingAccountList;

    public IReadOnlyList<AccountSummary> Accounts { get; private set; } = Array.Empty<AccountSummary>();

    public IReadOnlyList<MeterSummary> Meters { get; private set; } = Array.Empty<MeterSummary>();

    public string? SelectedAccountNumber { get; private set; }

    public string? SelectedMeterPointIdentifier { get; private set; }

    public DateOnly? PeriodStart { get; private set; }

    public DateOnly? PeriodEnd { get; private set; }

    public PeriodCostResult? PeriodCost { get; private set; }

    /// <summary>Agreement overlap or similar blocking outcome without a period total (FR-013).</summary>
    public AgilePeriodCostError? BlockingError { get; private set; }

    /// <summary>Retryable failure for the current preparation step (FR-022).</summary>
    public AgilePeriodCostError? FailureError { get; private set; }

    public event Action? StateChanged;

    public bool ShowAccountMeterSelectors =>
        SessionState is not UiSessionState.LoadingAccountList and not UiSessionState.AccountListMessageOnly;

    public bool ShowMeterSelectorArea =>
        ShowAccountMeterSelectors
        && SessionState != UiSessionState.LoadingAccountList
        && (Accounts.Count > 0 || !string.IsNullOrEmpty(SelectedAccountNumber));

    public bool ShowPeriodControls =>
        CanRunAgileCost
        && SessionState is UiSessionState.AwaitingCostTrigger
            or UiSessionState.LoadingPeriodCost
            or UiSessionState.PeriodCostReady
            or UiSessionState.PeriodCostBlocking
            or UiSessionState.PeriodCostRetryableFailure;

    public bool AccountSelectorDisabled =>
        SessionState is UiSessionState.LoadingMeters or UiSessionState.LoadingPeriodCost;

    public bool MeterSelectorDisabled => SessionState is UiSessionState.LoadingPeriodCost;

    public bool PeriodControlsDisabled => false;

    public bool HasEligibleImportMeters => Meters.Any(m => m.IsSelectableForAgileCost);

    public int EligibleImportMeterCount => Meters.Count(m => m.IsSelectableForAgileCost);

    public bool ShowContextSummary =>
        ShowAccountMeterSelectors
        && (Accounts.Count > 1 || EligibleImportMeterCount > 1);

    public bool ShowNoEligibleImportNotice =>
        ShowAccountMeterSelectors
        && SessionState is not UiSessionState.LoadingMeters
        && !string.IsNullOrEmpty(SelectedAccountNumber)
        && Meters.Count > 0
        && !HasEligibleImportMeters;

    public MeterSummary? SelectedMeter =>
        SelectedMeterPointIdentifier is null
            ? null
            : Meters.FirstOrDefault(m => m.MeterPointIdentifier == SelectedMeterPointIdentifier);

    public bool ShowWrongMeterNotice =>
        SelectedMeter is { IsSelectableForAgileCost: false } meter
        && (meter.FuelLabel is "Gas" or "Electricity export");

    public bool CanRunAgileCost =>
        SelectedMeter is { IsSelectableForAgileCost: true }
        && !ShowNoEligibleImportNotice;

    public bool ShowAccountListMessageOnly => SessionState == UiSessionState.AccountListMessageOnly;

    public bool ShowAccountMeterSkeletons => SessionState == UiSessionState.LoadingAccountList;

    public bool ShowMeterSkeletonOnly =>
        SessionState == UiSessionState.LoadingMeters && !string.IsNullOrEmpty(SelectedAccountNumber);

    public bool ShowRetry =>
        FailureError is { CanRetry: true } error
        && SessionState is UiSessionState.AccountListMessageOnly
            or UiSessionState.MeterListFailed
            or UiSessionState.PeriodCostRetryableFailure
        && SessionState != UiSessionState.LoadingAccountList
        && SessionState != UiSessionState.LoadingMeters
        && SessionState != UiSessionState.LoadingPeriodCost;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LoadAccountsAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task RetryAsync(CancellationToken cancellationToken = default) =>
        FailureError?.RetryStep switch
        {
            PreparationRetryStep.MeterList when SelectedAccountNumber is { } account =>
                RetryMeterListAsync(account, cancellationToken),
            PreparationRetryStep.PeriodCost => RetryPeriodCostAsync(cancellationToken),
            _ => RetryAccountListAsync(cancellationToken),
        };

    public Task RetryAccountListAsync(CancellationToken cancellationToken = default) =>
        LoadAccountsAsync(cancellationToken);

    public async Task RetryMeterListAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        SelectedAccountNumber = accountNumber;
        await LoadMetersForAccountAsync(accountNumber, cancellationToken).ConfigureAwait(false);
    }

    public async Task RetryPeriodCostAsync(CancellationToken cancellationToken = default)
    {
        ClearCostPresentation();
        FailureError = null;
        BlockingError = null;

        if (PeriodStart is not null && PeriodEnd is not null && CanRunAgileCost)
        {
            await StartPeriodCostAsync(PeriodStart.Value, PeriodEnd.Value, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task SelectAccountAsync(string? accountNumber, CancellationToken cancellationToken = default)
    {
        if (SelectedAccountNumber == accountNumber)
        {
            return;
        }

        ClearCostPresentation();
        SelectedAccountNumber = accountNumber;
        SelectedMeterPointIdentifier = null;
        PeriodStart = null;
        PeriodEnd = null;
        FailureError = null;
        BlockingError = null;
        Meters = Array.Empty<MeterSummary>();

        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            SessionState = UiSessionState.SelectorsIdle;
            Notify();
            return;
        }

        await LoadMetersForAccountAsync(accountNumber, cancellationToken).ConfigureAwait(false);
    }

    public async Task SelectMeterAsync(string? meterPointIdentifier, CancellationToken cancellationToken = default)
    {
        if (SelectedMeterPointIdentifier == meterPointIdentifier)
        {
            return;
        }

        ClearCostPresentation();
        SelectedMeterPointIdentifier = meterPointIdentifier;
        FailureError = null;
        BlockingError = null;
        PeriodStart = null;
        PeriodEnd = null;

        if (string.IsNullOrWhiteSpace(meterPointIdentifier))
        {
            SessionState = UiSessionState.SelectorsIdle;
            Notify();
            return;
        }

        var meter = Meters.FirstOrDefault(m => m.MeterPointIdentifier == meterPointIdentifier);
        if (meter is not { IsSelectableForAgileCost: true })
        {
            SessionState = UiSessionState.SelectorsIdle;
            Notify();
            return;
        }

        await PrefillDefaultPeriodAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task CommitPeriodRangeAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken = default)
    {
        PeriodStart = start;
        PeriodEnd = end;
        FailureError = null;
        BlockingError = null;

        if (!CanRunAgileCost)
        {
            Notify();
            return Task.CompletedTask;
        }

        if (!_presets.IsValidRange(start, end, UkCalendar.Yesterday))
        {
            BlockingError = BuildInvalidPeriodError(start, end);
            SessionState = UiSessionState.PeriodCostBlocking;
            Notify();
            return Task.CompletedTask;
        }

        ClearCostPresentation();
        return StartPeriodCostAsync(start, end, cancellationToken);
    }

    private async Task LoadAccountsAsync(CancellationToken outerToken)
    {
        SessionState = UiSessionState.LoadingAccountList;
        ClearCostPresentation();
        Accounts = Array.Empty<AccountSummary>();
        Meters = Array.Empty<MeterSummary>();
        SelectedAccountNumber = null;
        SelectedMeterPointIdentifier = null;
        FailureError = null;
        BlockingError = null;
        Notify();

        var generation = 0;
        try
        {
            var stepToken = BeginStepLoad(outerToken, out generation);
            var result = await _service.GetAccountsAsync(stepToken).ConfigureAwait(false);
            if (!IsCurrentLoad(generation))
            {
                return;
            }

            if (!result.IsSuccess)
            {
                ApplyAccountListFailure(result.Error!);
                Notify();
                return;
            }

            Accounts = result.Value!;
            if (Accounts.Count == 1)
            {
                await SelectAccountAsync(Accounts[0].AccountNumber, outerToken).ConfigureAwait(false);
                return;
            }

            SessionState = UiSessionState.SelectorsIdle;
            Notify();
        }
        catch (OperationCanceledException) when (IsStepTimeout(outerToken))
        {
            ApplyAccountListFailure(PreparationTimedOutError(PreparationRetryStep.AccountList));
            Notify();
        }
        catch (OperationCanceledException) when (!IsCurrentLoad(generation))
        {
        }
        catch (OperationCanceledException)
        {
            ApplyAccountListFailure(UnexpectedPreparationError(PreparationRetryStep.AccountList));
            Notify();
        }
        catch (Exception)
        {
            ApplyAccountListFailure(UnexpectedPreparationError(PreparationRetryStep.AccountList));
            Notify();
        }
    }

    private async Task LoadMetersForAccountAsync(string accountNumber, CancellationToken outerToken)
    {
        SessionState = UiSessionState.LoadingMeters;
        Meters = Array.Empty<MeterSummary>();
        SelectedMeterPointIdentifier = null;
        ClearCostPresentation();
        Notify();

        var generation = 0;
        try
        {
            var stepToken = BeginStepLoad(outerToken, out generation);
            var result = await _service.GetMetersAsync(accountNumber, stepToken).ConfigureAwait(false);
            if (!IsCurrentLoad(generation))
            {
                return;
            }

            if (!result.IsSuccess)
            {
                SessionState = UiSessionState.MeterListFailed;
                FailureError = result.Error;
                Notify();
                return;
            }

            Meters = result.Value!;
            var eligible = Meters.Where(m => m.IsSelectableForAgileCost).ToList();
            if (eligible.Count == 1)
            {
                SelectedMeterPointIdentifier = eligible[0].MeterPointIdentifier;
                await PrefillDefaultPeriodAsync(outerToken).ConfigureAwait(false);
                return;
            }

            SessionState = UiSessionState.SelectorsIdle;
            Notify();
        }
        catch (OperationCanceledException) when (IsStepTimeout(outerToken))
        {
            SessionState = UiSessionState.MeterListFailed;
            FailureError = PreparationTimedOutError(PreparationRetryStep.MeterList);
            Notify();
        }
        catch (OperationCanceledException) when (!IsCurrentLoad(generation))
        {
        }
        catch (OperationCanceledException)
        {
            SessionState = UiSessionState.MeterListFailed;
            FailureError = UnexpectedPreparationError(PreparationRetryStep.MeterList);
            Notify();
        }
        catch (Exception)
        {
            SessionState = UiSessionState.MeterListFailed;
            FailureError = UnexpectedPreparationError(PreparationRetryStep.MeterList);
            Notify();
        }
    }

    private async Task PrefillDefaultPeriodAsync(CancellationToken outerToken)
    {
        if (SelectedAccountNumber is null || SelectedMeterPointIdentifier is null)
        {
            SessionState = UiSessionState.SelectorsIdle;
            Notify();
            return;
        }

        SessionState = UiSessionState.AwaitingCostTrigger;
        ClearCostPresentation();
        Notify();

        var generation = 0;
        try
        {
            var stepToken = BeginStepLoad(outerToken, out generation);
            var defaultPeriod = await _service
                .GetDefaultPeriodAsync(SelectedAccountNumber, SelectedMeterPointIdentifier, stepToken)
                .ConfigureAwait(false);

            if (!IsCurrentLoad(generation))
            {
                return;
            }

            if (!defaultPeriod.IsSuccess)
            {
                if (defaultPeriod.Error is { } defaultError)
                {
                    ApplyDefaultPeriodFailure(defaultError);
                }

                Notify();
                return;
            }

            PeriodStart = defaultPeriod.Value!.StartDate;
            PeriodEnd = defaultPeriod.Value.EndDate;
            SessionState = UiSessionState.AwaitingCostTrigger;
            Notify();
        }
        catch (OperationCanceledException) when (IsStepTimeout(outerToken))
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = PreparationTimedOutError(PreparationRetryStep.PeriodCost);
            Notify();
        }
        catch (OperationCanceledException) when (!IsCurrentLoad(generation))
        {
        }
        catch (OperationCanceledException)
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = UnexpectedPreparationError(PreparationRetryStep.PeriodCost);
            Notify();
        }
        catch (Exception)
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = UnexpectedPreparationError(PreparationRetryStep.PeriodCost);
            Notify();
        }
    }

    private async Task StartPeriodCostAsync(DateOnly start, DateOnly end, CancellationToken outerToken)
    {
        if (SelectedAccountNumber is null || SelectedMeterPointIdentifier is null)
        {
            SessionState = UiSessionState.AwaitingCostTrigger;
            Notify();
            return;
        }

        SessionState = UiSessionState.LoadingPeriodCost;
        ClearCostPresentation();
        Notify();

        var generation = 0;
        try
        {
            var stepToken = BeginStepLoad(outerToken, out generation);
            var request = new AgilePeriodCostRequest(
                SelectedAccountNumber,
                SelectedMeterPointIdentifier,
                start,
                end);

            var result = await _service.GetPeriodCostAsync(request, stepToken).ConfigureAwait(false);
            if (!IsCurrentLoad(generation))
            {
                return;
            }

            if (!result.IsSuccess)
            {
                ApplyPeriodCostFailure(result.Error!);
                Notify();
                return;
            }

            PeriodCost = result.Value;
            SessionState = UiSessionState.PeriodCostReady;
            FailureError = null;
            BlockingError = null;
            Notify();
        }
        catch (OperationCanceledException) when (IsStepTimeout(outerToken))
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = PreparationTimedOutError(PreparationRetryStep.PeriodCost);
            Notify();
        }
        catch (OperationCanceledException) when (!IsCurrentLoad(generation))
        {
        }
        catch (OperationCanceledException)
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = UnexpectedPreparationError(PreparationRetryStep.PeriodCost);
            Notify();
        }
        catch (Exception)
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = UnexpectedPreparationError(PreparationRetryStep.PeriodCost);
            Notify();
        }
    }

    private void ApplyAccountListFailure(AgilePeriodCostError error)
    {
        Accounts = Array.Empty<AccountSummary>();
        Meters = Array.Empty<MeterSummary>();
        SelectedAccountNumber = null;
        SelectedMeterPointIdentifier = null;
        SessionState = UiSessionState.AccountListMessageOnly;
        FailureError = error.WithRetryStep(PreparationRetryStep.AccountList);
        BlockingError = null;
    }

    private void ApplyDefaultPeriodFailure(AgilePeriodCostError error) =>
        ApplyPeriodCostFailure(error);

    private void ApplyPeriodCostFailure(AgilePeriodCostError error)
    {
        PeriodCost = null;
        if (error.Kind is AgilePeriodCostErrorKind.AgreementOverlap or AgilePeriodCostErrorKind.InvalidPeriod
            or AgilePeriodCostErrorKind.NotAgileImport or AgilePeriodCostErrorKind.WrongMeterKind
            or AgilePeriodCostErrorKind.NoEligibleImportMeter)
        {
            BlockingError = error;
            FailureError = null;
            SessionState = UiSessionState.PeriodCostBlocking;
            return;
        }

        if (error.CanRetry)
        {
            SessionState = UiSessionState.PeriodCostRetryableFailure;
            FailureError = error.RetryStep is null
                ? error.WithRetryStep(PreparationRetryStep.PeriodCost)
                : error;
            BlockingError = null;
            return;
        }

        BlockingError = error;
        FailureError = null;
        SessionState = UiSessionState.PeriodCostBlocking;
    }

    private void ClearCostPresentation()
    {
        PeriodCost = null;
        BlockingError = null;
    }

    private AgilePeriodCostError BuildInvalidPeriodError(DateOnly start, DateOnly end)
    {
        if (start > end || end > UkCalendar.Yesterday)
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.InvalidPeriod,
                "Choose dates up to yesterday in UK time, with the start date on or before the end date.",
                canRetry: false);
        }

        var earliest = _presets.MinStartDateForEnd(end);
        return new AgilePeriodCostError(
            AgilePeriodCostErrorKind.InvalidPeriod,
            $"The start date cannot be earlier than {earliest:dd MMM yyyy} for the chosen end date (twelve UK calendar months).",
            canRetry: false);
    }

    private static AgilePeriodCostError PreparationTimedOutError(PreparationRetryStep step) =>
        new(
            AgilePeriodCostErrorKind.PreparationTimedOut,
            "That step took too long. Try again, or choose a shorter period if loading your Agile cost.",
            canRetry: true,
            retryStep: step);

    private static AgilePeriodCostError UnexpectedPreparationError(PreparationRetryStep step) =>
        new(
            AgilePeriodCostErrorKind.Unexpected,
            "Something went wrong while preparing your Agile cost. Please try again.",
            canRetry: true,
            retryStep: step);

    private CancellationToken BeginStepLoad(CancellationToken outerToken, out int generation)
    {
        generation = ++_loadGeneration;
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(outerToken);
        _loadCts.CancelAfter(_preparationTimeout);
        return _loadCts.Token;
    }

    private bool IsCurrentLoad(int generation) => generation == _loadGeneration;

    private bool IsStepTimeout(CancellationToken outerToken) =>
        _loadCts is { IsCancellationRequested: true } && !outerToken.IsCancellationRequested;

    private void Notify() => StateChanged?.Invoke();

    public ValueTask DisposeAsync()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        return ValueTask.CompletedTask;
    }
}
