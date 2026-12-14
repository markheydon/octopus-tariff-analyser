using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using Octopus.TariffAnalyser.Octopus;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Orchestrates Octopus reads and the deterministic calculator.
/// </summary>
public sealed class AgilePeriodCostService : IAgilePeriodCostService
{
    private readonly IOctopusEnergyIntegration _integration;
    private readonly IAgilePeriodCalculator _calculator;
    private readonly IAnalysisPeriodPresets _presets;

    private IReadOnlyList<AccountSummary> _allowedAccounts = Array.Empty<AccountSummary>();
    private readonly Dictionary<string, IReadOnlyList<MeterSummary>> _allowedMetersByAccount = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates the application service.
    /// </summary>
    public AgilePeriodCostService(
        IOctopusEnergyIntegration integration,
        IAgilePeriodCalculator calculator,
        IAnalysisPeriodPresets presets)
    {
        _integration = integration;
        _calculator = calculator;
        _presets = presets;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AccountSummary>>> GetAccountsAsync(CancellationToken cancellationToken)
    {
        var result = await _integration.GetAccountsAsync(cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return Result<IReadOnlyList<AccountSummary>>.Failure(
                ScopeRetry(result.Error!, PreparationRetryStep.AccountList));
        }

        var accounts = result.Value!;
        if (accounts.Count == 0)
        {
            return Result<IReadOnlyList<AccountSummary>>.Failure(NoAccountsReturnedError());
        }

        _allowedAccounts = accounts;
        return Result<IReadOnlyList<AccountSummary>>.Success(accounts);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<MeterSummary>>> GetMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            return Result<IReadOnlyList<MeterSummary>>.Failure(InvalidPeriodError("Choose an account first."));
        }

        var result = await _integration.GetMetersAsync(accountNumber, cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
        {
            return Result<IReadOnlyList<MeterSummary>>.Failure(
                ScopeRetry(result.Error!, PreparationRetryStep.MeterList));
        }

        var meters = result.Value!;
        _allowedMetersByAccount[accountNumber] = meters;
        return Result<IReadOnlyList<MeterSummary>>.Success(meters);
    }

    /// <inheritdoc />
    public async Task<Result<AnalysisPeriod>> GetDefaultPeriodAsync(
        string accountNumber,
        string meterPointIdentifier,
        CancellationToken cancellationToken)
    {
        if (ValidateAccountMeterSelection(accountNumber, meterPointIdentifier) is { } selectionError)
        {
            return Result<AnalysisPeriod>.Failure(selectionError);
        }

        var meterResult = await _integration.GetElectricityMeterAsync(accountNumber, meterPointIdentifier, cancellationToken)
            .ConfigureAwait(false);
        if (!meterResult.IsSuccess)
        {
            return Result<AnalysisPeriod>.Failure(
                ScopeRetry(meterResult.Error!, PreparationRetryStep.PeriodCost));
        }

        var snapshot = meterResult.Value!;
        if (snapshot.IsExport)
        {
            return Result<AnalysisPeriod>.Failure(WrongMeterKindError());
        }

        var agileAgreements = snapshot.Agreements.Where(a => a.IsAgileImport).ToList();
        if (agileAgreements.Count == 0)
        {
            return Result<AnalysisPeriod>.Failure(NotAgileImportError());
        }

        var defaultAgreement = SelectDefaultAgileAgreement(agileAgreements);
        var ukYesterday = GetUkYesterday();
        var agreementEnd = AgreementLastUkDay(defaultAgreement, ukYesterday);
        var endDate = agreementEnd < ukYesterday ? agreementEnd : ukYesterday;

        var agreementStart = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(defaultAgreement.ValidFrom, OctopusEnergyTime.EuropeLondon).DateTime);
        var twelveMonthStart = _presets.MinStartDateForEnd(endDate);
        var startDate = agreementStart > twelveMonthStart ? agreementStart : twelveMonthStart;

        if (startDate > endDate)
        {
            startDate = endDate;
        }

        return Result<AnalysisPeriod>.Success(new AnalysisPeriod(startDate, endDate));
    }

    /// <inheritdoc />
    public async Task<Result<PeriodCostResult>> GetPeriodCostAsync(
        AgilePeriodCostRequest request,
        CancellationToken cancellationToken)
    {
        if (ValidateRequest(request) is { } validationError)
        {
            return Result<PeriodCostResult>.Failure(validationError);
        }

        var ukYesterday = GetUkYesterday();
        if (!_presets.IsValidRange(request.StartDate, request.EndDate, ukYesterday))
        {
            return Result<PeriodCostResult>.Failure(InvalidPeriodError(request.StartDate, request.EndDate, ukYesterday));
        }

        var meterResult = await _integration.GetElectricityMeterAsync(
            request.AccountNumber,
            request.MeterPointIdentifier,
            cancellationToken).ConfigureAwait(false);
        if (!meterResult.IsSuccess)
        {
            return Result<PeriodCostResult>.Failure(
                ScopeRetry(meterResult.Error!, PreparationRetryStep.PeriodCost));
        }

        var snapshot = meterResult.Value!;
        if (snapshot.IsExport)
        {
            return Result<PeriodCostResult>.Failure(WrongMeterKindError());
        }

        var period = new AnalysisPeriod(request.StartDate, request.EndDate);
        var agreementResult = AgreementCoverage.ResolveSingleCoveringAgreement(snapshot.Agreements, period);
        if (!agreementResult.IsSuccess)
        {
            return Result<PeriodCostResult>.Failure(agreementResult.Error!);
        }

        var agreement = agreementResult.Value!;

        var consumptionResult = await _integration.GetElectricityConsumptionAsync(
            request.AccountNumber,
            request.MeterPointIdentifier,
            snapshot.MeterSerialNumber,
            period,
            cancellationToken).ConfigureAwait(false);
        if (!consumptionResult.IsSuccess)
        {
            return Result<PeriodCostResult>.Failure(
                ScopeRetry(consumptionResult.Error!, PreparationRetryStep.PeriodCost));
        }

        var unitRatesResult = await _integration.GetStandardUnitRatesAsync(
            agreement.TariffCode,
            period,
            cancellationToken).ConfigureAwait(false);
        if (!unitRatesResult.IsSuccess)
        {
            return Result<PeriodCostResult>.Failure(
                ScopeRetry(unitRatesResult.Error!, PreparationRetryStep.PeriodCost));
        }

        var standingResult = await _integration.GetStandingChargesAsync(
            agreement.TariffCode,
            period,
            cancellationToken).ConfigureAwait(false);
        if (!standingResult.IsSuccess)
        {
            return Result<PeriodCostResult>.Failure(
                ScopeRetry(standingResult.Error!, PreparationRetryStep.PeriodCost));
        }

        var result = _calculator.Calculate(
            period,
            agreement,
            consumptionResult.Value!,
            unitRatesResult.Value!,
            standingResult.Value!);

        return Result<PeriodCostResult>.Success(result);
    }

    private AgilePeriodCostError? ValidateRequest(AgilePeriodCostRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AccountNumber) ||
            string.IsNullOrWhiteSpace(request.MeterPointIdentifier))
        {
            return InvalidPeriodError("Choose an account and electricity import meter.");
        }

        return ValidateAccountMeterSelection(request.AccountNumber, request.MeterPointIdentifier);
    }

    private AgilePeriodCostError? ValidateAccountMeterSelection(string accountNumber, string meterPointIdentifier)
    {
        if (_allowedAccounts.Count == 0)
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.AccessDenied,
                "Load your Octopus accounts before requesting a period cost.",
                canRetry: true,
                retryStep: PreparationRetryStep.AccountList);
        }

        if (!_allowedAccounts.Any(a => string.Equals(a.AccountNumber, accountNumber, StringComparison.Ordinal)))
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.AccessDenied,
                "That account is not in the list from your last successful account load.",
                canRetry: true,
                retryStep: PreparationRetryStep.PeriodCost);
        }

        if (_allowedMetersByAccount.TryGetValue(accountNumber, out var meters) &&
            !meters.Any(m =>
                string.Equals(m.MeterPointIdentifier, meterPointIdentifier, StringComparison.Ordinal) &&
                string.Equals(m.FuelLabel, "Electricity import", StringComparison.Ordinal)))
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.WrongMeterKind,
                "That meter is not an electricity import meter on this account.",
                canRetry: false);
        }

        return null;
    }

    private static TariffAgreement SelectDefaultAgileAgreement(IReadOnlyList<TariffAgreement> agileAgreements)
    {
        var open = agileAgreements.FirstOrDefault(a => a.ValidTo is null);
        if (open is not null)
        {
            return open;
        }

        return agileAgreements
            .OrderByDescending(a => a.ValidTo)
            .First();
    }

    private static DateOnly AgreementLastUkDay(TariffAgreement agreement, DateOnly ukYesterday) =>
        agreement.ValidTo is null
            ? ukYesterday
            : TariffAgreementValidity.LastCoveredUkDate(agreement) ?? ukYesterday;

    private static DateOnly GetUkYesterday()
    {
        var ukNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, OctopusEnergyTime.EuropeLondon);
        return DateOnly.FromDateTime(ukNow.Date).AddDays(-1);
    }

    private AgilePeriodCostError InvalidPeriodError(DateOnly start, DateOnly end, DateOnly ukYesterday)
    {
        if (start > end || end > ukYesterday)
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

    private static AgilePeriodCostError InvalidPeriodError(string message) =>
        new(AgilePeriodCostErrorKind.InvalidPeriod, message, canRetry: false);

    private static AgilePeriodCostError NoAccountsReturnedError() =>
        new(
            AgilePeriodCostErrorKind.NoAccountsReturned,
            "No Octopus accounts were returned for your access. Check your access is set up to open your accounts and try again.",
            canRetry: true,
            retryStep: PreparationRetryStep.AccountList,
            useNeutralAccessWording: true);

    private static AgilePeriodCostError ScopeRetry(AgilePeriodCostError error, PreparationRetryStep step) =>
        error.CanRetry ? error.WithRetryStep(step) : error;

    private static AgilePeriodCostError WrongMeterKindError() =>
        new(
            AgilePeriodCostErrorKind.WrongMeterKind,
            "This question only covers one electricity import meter on Octopus Agile.",
            canRetry: false);

    private static AgilePeriodCostError NotAgileImportError() =>
        new(
            AgilePeriodCostErrorKind.NotAgileImport,
            NeverOnAgileMessage,
            canRetry: false);

    private const string NeverOnAgileMessage = "This meter has never been on Octopus Agile.";
}
