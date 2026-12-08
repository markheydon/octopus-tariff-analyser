using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;

namespace Octopus.TariffAnalyser.Web.Components.AgilePeriodCost;

/// <summary>
/// Blazor loading phases for the Agile period cost screen (FR-023).
/// </summary>
public enum UiSessionState
{
    /// <summary>Initial account list load.</summary>
    LoadingAccounts,

    /// <summary>Meter list refresh for the chosen account.</summary>
    LoadingMeters,

    /// <summary>Period cost computation in progress.</summary>
    LoadingCost,

    /// <summary>Selectors and results (when applicable) are ready to show.</summary>
    Ready,

    /// <summary>A user-visible error with optional retry (FR-022).</summary>
    Failed,
}

/// <summary>
/// Coordinates multi-step loading for the Agile period cost page (FR-023, SC-006).
/// </summary>
public sealed class AgilePeriodCostPageCoordinator : IAsyncDisposable
{
    private readonly IAgilePeriodCostService _service;
    private readonly IAnalysisPeriodPresets _presets;
    private CancellationTokenSource? _loadCts;

    public AgilePeriodCostPageCoordinator(IAgilePeriodCostService service, IAnalysisPeriodPresets presets)
    {
        _service = service;
        _presets = presets;
    }

    public UiSessionState SessionState { get; private set; } = UiSessionState.LoadingAccounts;

    public IReadOnlyList<AccountSummary> Accounts { get; private set; } = Array.Empty<AccountSummary>();

    public IReadOnlyList<MeterSummary> Meters { get; private set; } = Array.Empty<MeterSummary>();

    public string? SelectedAccountNumber { get; private set; }

    public string? SelectedMeterPointIdentifier { get; private set; }

    public DateOnly? PeriodStart { get; private set; }

    public DateOnly? PeriodEnd { get; private set; }

    public PeriodCostResult? PeriodCost { get; private set; }

    /// <summary>Agreement overlap or similar blocking outcome without a period total (FR-013).</summary>
    public AgilePeriodCostError? BlockingError { get; private set; }

    /// <summary>General failure surfaced with retry (T052).</summary>
    public AgilePeriodCostError? FailureError { get; private set; }

    public event Action? StateChanged;

    public bool HasEligibleImportMeters => Meters.Any(m => m.IsSelectableForAgileCost);

    public bool ShowNoEligibleImportNotice =>
        SessionState is UiSessionState.Ready or UiSessionState.LoadingCost or UiSessionState.Failed
        && !string.IsNullOrEmpty(SelectedAccountNumber)
        && SessionState != UiSessionState.LoadingMeters
        && Meters.Count > 0
        && !HasEligibleImportMeters;

    public MeterSummary? SelectedMeter =>
        SelectedMeterPointIdentifier is null
            ? null
            : Meters.FirstOrDefault(m => m.MeterPointIdentifier == SelectedMeterPointIdentifier);

    public bool ShowWrongMeterNotice =>
        SelectedMeter is { IsSelectableForAgileCost: false } meter
        && (meter.FuelLabel is "Gas" or "Electricity export");

    /// <summary>
    /// Eligible import meter chosen; period controls and cost UI may be shown (FR-023).
    /// Period dates are filled before <see cref="GetPeriodCostAsync"/> runs.
    /// </summary>
    public bool CanRunAgileCost =>
        SelectedMeter is { IsSelectableForAgileCost: true }
        && !ShowNoEligibleImportNotice;

    public bool InputsDisabled => SessionState == UiSessionState.LoadingCost;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await LoadAccountsAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RetryAsync(CancellationToken cancellationToken = default)
    {
        FailureError = null;
        BlockingError = null;
        await InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Retries cost load without clearing account and meter selection (FR-022).</summary>
    public async Task RetryCostAsync(CancellationToken cancellationToken = default)
    {
        FailureError = null;
        BlockingError = null;
        PeriodCost = null;

        if (PeriodStart is not null && PeriodEnd is not null
            && SelectedMeter is { IsSelectableForAgileCost: true }
            && !ShowNoEligibleImportNotice)
        {
            await SetPeriodAndLoadCostAsync(PeriodStart.Value, PeriodEnd.Value, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (SelectedMeter is { IsSelectableForAgileCost: true }
            && !string.IsNullOrEmpty(SelectedAccountNumber)
            && !string.IsNullOrEmpty(SelectedMeterPointIdentifier))
        {
            await LoadDefaultPeriodAndCostAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task SelectAccountAsync(string? accountNumber, CancellationToken cancellationToken = default)
    {
        if (SelectedAccountNumber == accountNumber)
        {
            return;
        }

        SelectedAccountNumber = accountNumber;
        SelectedMeterPointIdentifier = null;
        PeriodCost = null;
        BlockingError = null;
        FailureError = null;
        PeriodStart = null;
        PeriodEnd = null;
        Meters = Array.Empty<MeterSummary>();

        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            SessionState = UiSessionState.Ready;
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

        SelectedMeterPointIdentifier = meterPointIdentifier;
        PeriodCost = null;
        BlockingError = null;
        FailureError = null;
        PeriodStart = null;
        PeriodEnd = null;

        if (string.IsNullOrWhiteSpace(meterPointIdentifier))
        {
            SessionState = UiSessionState.Ready;
            Notify();
            return;
        }

        var meter = Meters.FirstOrDefault(m => m.MeterPointIdentifier == meterPointIdentifier);
        if (meter is not { IsSelectableForAgileCost: true })
        {
            PeriodCost = null;
            BlockingError = null;
            FailureError = null;
            SessionState = UiSessionState.Ready;
            Notify();
            return;
        }

        await LoadDefaultPeriodAndCostAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task ApplyPresetAsync(PresetKind kind, CancellationToken cancellationToken = default)
    {
        if (!CanRunAgileCost)
        {
            return;
        }

        var period = _presets.Compute(kind, PeriodEnd, UkCalendar.Yesterday);
        await SetPeriodAndLoadCostAsync(period.StartDate, period.EndDate, cancellationToken).ConfigureAwait(false);
    }

    public async Task SetPeriodAndLoadCostAsync(
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken = default)
    {
        PeriodStart = start;
        PeriodEnd = end;
        FailureError = null;
        BlockingError = null;
        PeriodCost = null;

        if (!CanRunAgileCost)
        {
            Notify();
            return;
        }

        if (!_presets.IsValidRange(start, end, UkCalendar.Yesterday))
        {
            BlockingError = new AgilePeriodCostError(
                AgilePeriodCostErrorKind.InvalidPeriod,
                "Choose dates up to yesterday in UK time, with the start date on or before the end date.",
                canRetry: false);
            SessionState = UiSessionState.Ready;
            Notify();
            return;
        }

        await LoadCostAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RestoreDefaultPeriodAsync(CancellationToken cancellationToken = default)
    {
        if (!CanRunAgileCost || SelectedAccountNumber is null || SelectedMeterPointIdentifier is null)
        {
            return;
        }

        SessionState = UiSessionState.LoadingCost;
        FailureError = null;
        BlockingError = null;
        PeriodCost = null;
        Notify();

        var token = BeginLoad(cancellationToken);
        var defaultPeriod = await _service
            .GetDefaultPeriodAsync(SelectedAccountNumber, SelectedMeterPointIdentifier, token)
            .ConfigureAwait(false);

        if (!defaultPeriod.IsSuccess)
        {
            ApplyCostFailure(defaultPeriod.Error!);
            Notify();
            return;
        }

        PeriodStart = defaultPeriod.Value!.StartDate;
        PeriodEnd = defaultPeriod.Value.EndDate;
        await LoadCostAsync(token).ConfigureAwait(false);
    }

    private async Task LoadAccountsAsync(CancellationToken cancellationToken)
    {
        SessionState = UiSessionState.LoadingAccounts;
        FailureError = null;
        BlockingError = null;
        Notify();

        var token = BeginLoad(cancellationToken);
        var result = await _service.GetAccountsAsync(token).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            Accounts = Array.Empty<AccountSummary>();
            Meters = Array.Empty<MeterSummary>();
            SelectedAccountNumber = null;
            SelectedMeterPointIdentifier = null;
            SessionState = UiSessionState.Failed;
            FailureError = result.Error;
            Notify();
            return;
        }

        Accounts = result.Value!;
        if (Accounts.Count == 1)
        {
            await SelectAccountAsync(Accounts[0].AccountNumber, token).ConfigureAwait(false);
            return;
        }

        SessionState = UiSessionState.Ready;
        Notify();
    }

    private async Task LoadMetersForAccountAsync(string accountNumber, CancellationToken cancellationToken)
    {
        SessionState = UiSessionState.LoadingMeters;
        Notify();

        var token = BeginLoad(cancellationToken);
        var result = await _service.GetMetersAsync(accountNumber, token).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            SessionState = UiSessionState.Failed;
            FailureError = result.Error;
            Notify();
            return;
        }

        Meters = result.Value!;
        var eligible = Meters.Where(m => m.IsSelectableForAgileCost).ToList();
        if (eligible.Count == 1)
        {
            SelectedMeterPointIdentifier = eligible[0].MeterPointIdentifier;
            await LoadDefaultPeriodAndCostAsync(token).ConfigureAwait(false);
            return;
        }

        SessionState = UiSessionState.Ready;
        Notify();
    }

    private async Task LoadDefaultPeriodAndCostAsync(CancellationToken cancellationToken)
    {
        if (SelectedAccountNumber is null || SelectedMeterPointIdentifier is null)
        {
            SessionState = UiSessionState.Ready;
            Notify();
            return;
        }

        SessionState = UiSessionState.LoadingCost;
        PeriodCost = null;
        BlockingError = null;
        FailureError = null;
        Notify();

        var token = BeginLoad(cancellationToken);
        var defaultPeriod = await _service
            .GetDefaultPeriodAsync(SelectedAccountNumber, SelectedMeterPointIdentifier, token)
            .ConfigureAwait(false);

        if (!defaultPeriod.IsSuccess)
        {
            ApplyCostFailure(defaultPeriod.Error!);
            Notify();
            return;
        }

        PeriodStart = defaultPeriod.Value!.StartDate;
        PeriodEnd = defaultPeriod.Value.EndDate;
        await LoadCostAsync(token).ConfigureAwait(false);
    }

    private async Task LoadCostAsync(CancellationToken cancellationToken)
    {
        if (SelectedAccountNumber is null
            || SelectedMeterPointIdentifier is null
            || PeriodStart is null
            || PeriodEnd is null)
        {
            SessionState = UiSessionState.Ready;
            Notify();
            return;
        }

        SessionState = UiSessionState.LoadingCost;
        PeriodCost = null;
        Notify();

        var token = BeginLoad(cancellationToken);
        var request = new AgilePeriodCostRequest(
            SelectedAccountNumber,
            SelectedMeterPointIdentifier,
            PeriodStart.Value,
            PeriodEnd.Value);

        var result = await _service.GetPeriodCostAsync(request, token).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            ApplyCostFailure(result.Error!);
            Notify();
            return;
        }

        PeriodCost = result.Value;
        BlockingError = null;
        FailureError = null;
        SessionState = UiSessionState.Ready;
        Notify();
    }

    private void ApplyCostFailure(AgilePeriodCostError error)
    {
        PeriodCost = null;
        if (error.Kind is AgilePeriodCostErrorKind.AgreementOverlap or AgilePeriodCostErrorKind.InvalidPeriod)
        {
            BlockingError = error;
            FailureError = null;
            SessionState = UiSessionState.Ready;
            return;
        }

        if (error.CanRetry)
        {
            SessionState = UiSessionState.Failed;
            FailureError = error;
            BlockingError = null;
            return;
        }

        BlockingError = error;
        FailureError = null;
        SessionState = UiSessionState.Ready;
    }

    private CancellationToken BeginLoad(CancellationToken cancellationToken)
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        return _loadCts.Token;
    }

    private void Notify() => StateChanged?.Invoke();

    public ValueTask DisposeAsync()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        return ValueTask.CompletedTask;
    }
}
