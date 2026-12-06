using System.Net;
using BlazorBlueprint.Components;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Presentation;
using Octopus.TariffAnalyser.Pricing;
using Octopus.TariffAnalyser.Tariffs;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client;
using OctopusEnergy.Client.Models.Accounts;
using OctopusEnergy.Client.Models.Consumption;
using OctopusEnergy.Client.Models.Products;
using OctopusEnergy.Client.Models.Viewer;

namespace Octopus.TariffAnalyser.Web.Services;

/// <summary>
/// Loads Octopus data and runs the pure period cost calculator for the UI.
/// </summary>
public sealed class AgilePeriodReportService(IOctopusEnergyClient client)
{
    /// <summary>
    /// Loads account numbers for the configured API key.
    /// </summary>
    public async Task<AccountDiscovery> DiscoverAccountsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var viewer = await client.Viewer.GetViewerAsync(cancellationToken).ConfigureAwait(false);
            var numbers = viewer.AccountNumbers?.ToList() ?? [];
            if (numbers.Count == 0)
            {
                return new AccountDiscovery
                {
                    BlockingReport = Refusal(ReportOutcome.NoAccounts, "No accounts are linked to this API key.").Report,
                };
            }

            var accounts = new List<AccountChoice>();
            foreach (var number in numbers)
            {
                try
                {
                    var account = await client.Accounts.GetAsync(number, cancellationToken).ConfigureAwait(false);
                    var meters = MapRequestFormMeters(account);
                    var selectable = meters.Any(m => m.Selectable);
                    var summary = FirstPropertySummary(account);
                    accounts.Add(new AccountChoice(
                        number,
                        SupplyLabels.FormatAccountChoice(number, summary),
                        selectable));
                }
                catch (Exception ex) when (IsInaccessibleAccount(ex))
                {
                    // Viewer can list legacy accounts the key no longer reaches; omit them from the picker.
                }
            }

            if (accounts.Count == 0)
            {
                return new AccountDiscovery
                {
                    BlockingReport = Refusal(
                        ReportOutcome.NoAccounts,
                        "No accounts on this API key could be loaded. Check that the key still has access to your properties.").Report,
                };
            }

            return new AccountDiscovery { Accounts = accounts };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return new AccountDiscovery { BlockingReport = ApiFailureReport(ex).Report };
        }
    }

    /// <summary>
    /// Lists every meter on an account for the request form.
    /// </summary>
    public async Task<MeterDiscovery> DiscoverMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var account = await client.Accounts.GetAsync(accountNumber, cancellationToken).ConfigureAwait(false);
            var meters = MapRequestFormMeters(account);
            return new MeterDiscovery { Meters = meters };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return new MeterDiscovery { BlockingReport = ApiFailureReport(ex).Report };
        }
    }

    /// <summary>
    /// Builds date-picker constraints for a selectable import electricity meter.
    /// </summary>
    public async Task<AgilePeriodDatePickerContext?> LoadDatePickerContextAsync(
        string accountNumber,
        RequestFormMeter meter,
        CancellationToken cancellationToken = default)
    {
        if (!meter.Selectable || meter.IsExport)
        {
            return null;
        }

        try
        {
            var importMeter = meter.ToImportMeter();
            var agileAgreements = AgilePeriodDateWindow.GetAgileImportAgreements(importMeter);
            if (agileAgreements.Count == 0)
            {
                return null;
            }

            var scanStart = AgilePeriodDateWindow.GetEarliestAgileStart(importMeter)
                ?? EuropeLondonCalendar.Today;
            var scanEnd = AgilePeriodDateWindow.GetLatestAgileEnd(importMeter);
            if (scanEnd > EuropeLondonCalendar.Today)
            {
                scanEnd = EuropeLondonCalendar.Today;
            }

            var periodFrom = AnalysisPeriod.RangeStartInstant(scanStart);
            var periodTo = AnalysisPeriod.RangeEndExclusiveInstant(scanEnd);
            var chargeRequest = new TariffChargeListRequest { PeriodFrom = periodFrom, PeriodTo = periodTo };

            var ratesByTariff = new Dictionary<string, AgilePeriodDateWindow.TariffChargeSets>(StringComparer.Ordinal);
            foreach (var agreement in agileAgreements.GroupBy(a => a.TariffCode).Select(g => g.First()))
            {
                var tariff = agreement.ParsedTariffCode ?? TariffCode.Parse(agreement.TariffCode);
                var unitRates = await ToListAsync(
                    client.TariffRates.ListStandardUnitRatesAsync(tariff, chargeRequest, cancellationToken),
                    cancellationToken).ConfigureAwait(false);

                var standing = await ToListAsync(
                    client.TariffRates.ListStandingChargesAsync(tariff, chargeRequest, cancellationToken),
                    cancellationToken).ConfigureAwait(false);

                ratesByTariff[agreement.TariffCode] = new AgilePeriodDateWindow.TariffChargeSets(unitRates, standing);
            }

            var agreementDays = AgilePeriodDateWindow.BuildMergedAgreementDaysForScan(
                importMeter,
                scanStart,
                scanEnd,
                ratesByTariff);
            var latestPublished = AgilePeriodDateWindow.GetLatestFullyPublishedEndDate(scanStart, agreementDays);
            var (minDate, maxDate) = AgilePeriodDateWindow.GetSelectableBounds(importMeter, latestPublished);

            bool IsDisabled(DateTime dateTime)
            {
                var date = DateOnly.FromDateTime(dateTime.Date);
                if (date < minDate || date > maxDate)
                {
                    return true;
                }

                return !AgilePeriodDateWindow.IsWithinAnyAgileAgreement(importMeter, date);
            }

            var presets = BuildPresets(importMeter, latestPublished, minDate, maxDate);

            return new AgilePeriodDatePickerContext
            {
                MinDate = minDate,
                MaxDate = maxDate,
                LatestFullyPublishedEnd = latestPublished,
                IsDateDisabled = IsDisabled,
                Presets = presets,
            };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return null;
        }
    }

    /// <summary>
    /// Runs the period cost calculator for one resolved request.
    /// </summary>
    public async Task<AgilePeriodRunResult> RunReportAsync(
        AnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var account = await client.Accounts.GetAsync(request.AccountNumber, cancellationToken).ConfigureAwait(false);
            var meters = MapRequestFormMeters(account);
            var formMeter = meters.FirstOrDefault(m =>
                m.PointIdentifier == request.Mpan && m.SerialNumber == request.MeterSerialNumber);

            if (formMeter is null || !formMeter.Selectable || formMeter.IsExport)
            {
                return Refusal(ReportOutcome.NoImportMeter, "The selected meter cannot be priced on this slice.");
            }

            var meter = formMeter.ToImportMeter();

            var periodFrom = AnalysisPeriod.RangeStartInstant(request.StartDate);
            var periodTo = AnalysisPeriod.RangeEndExclusiveInstant(request.EndDate);

            var consumptionRequest = new ConsumptionListRequest
            {
                PeriodFrom = periodFrom,
                PeriodTo = periodTo,
            };

            var consumption = await ToListAsync(
                client.Consumption.ListElectricityAsync(
                    request.Mpan,
                    request.MeterSerialNumber,
                    consumptionRequest,
                    cancellationToken),
                cancellationToken).ConfigureAwait(false);

            if (!AgreementScopeValidator.TryResolveSingleAgileAgreement(
                    meter,
                    request.StartDate,
                    request.EndDate,
                    out var agreement,
                    out var scopeReport))
            {
                return new AgilePeriodRunResult { Report = scopeReport };
            }

            var tariff = agreement!.ParsedTariffCode
                ?? TariffCode.Parse(agreement.TariffCode);

            var chargeRequest = new TariffChargeListRequest
            {
                PeriodFrom = periodFrom,
                PeriodTo = periodTo,
            };

            var unitRates = await ToListAsync(
                client.TariffRates.ListStandardUnitRatesAsync(tariff, chargeRequest, cancellationToken),
                cancellationToken).ConfigureAwait(false);

            var standing = await ToListAsync(
                client.TariffRates.ListStandingChargesAsync(tariff, chargeRequest, cancellationToken),
                cancellationToken).ConfigureAwait(false);

            var calculation = PeriodCostCalculator.CalculateWithSlots(
                request,
                meter,
                consumption,
                unitRates,
                standing);

            var periodView = ReportChartSeries.BuildPeriodUnitRateView(
                request.StartDate,
                request.EndDate,
                calculation.Slots,
                calculation.Report.PeriodTotalPounds);

            return new AgilePeriodRunResult
            {
                Report = calculation.Report,
                Slots = calculation.Slots,
                PeriodUnitRateView = periodView,
            };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return ApiFailureReport(ex);
        }
    }

    private static List<DateRangeQuickPick> BuildPresets(
        ImportMeter meter,
        DateOnly? latestPublished,
        DateOnly minDate,
        DateOnly maxDate)
    {
        var presets = new List<DateRangeQuickPick>();
        var yesterday = EuropeLondonCalendar.Yesterday;
        AddPresetIfWithinSingleAgreement(
            presets,
            meter,
            minDate,
            maxDate,
            "Yesterday",
            yesterday,
            yesterday);

        if (AgilePeriodDateWindow.TryBuildLastSevenDaysRange(minDate, maxDate, latestPublished) is { } lastSeven)
        {
            AddPresetIfWithinSingleAgreement(
                presets,
                meter,
                minDate,
                maxDate,
                "Last 7 days",
                lastSeven.Start,
                lastSeven.End);
        }

        var presetEnd = AgilePeriodDateWindow.GetPresetEndIncludingTodayWhenPublished(meter, latestPublished);
        AddPresetIfWithinSingleAgreement(
            presets,
            meter,
            minDate,
            maxDate,
            "Last 30 days",
            presetEnd.AddDays(-29) < minDate ? minDate : presetEnd.AddDays(-29),
            presetEnd);

        var today = EuropeLondonCalendar.Today;
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        if (monthStart < minDate)
        {
            monthStart = minDate;
        }

        AddPresetIfWithinSingleAgreement(presets, meter, minDate, maxDate, "This month", monthStart, presetEnd);

        var yearStart = new DateOnly(today.Year, 1, 1);
        if (yearStart < minDate)
        {
            yearStart = minDate;
        }

        AddPresetIfWithinSingleAgreement(presets, meter, minDate, maxDate, "This year", yearStart, presetEnd);

        var previousMonth = today.AddMonths(-1);
        var lastMonthStart = new DateOnly(previousMonth.Year, previousMonth.Month, 1);
        var lastMonthEnd = lastMonthStart.AddMonths(1).AddDays(-1);
        AddPresetIfWithinSingleAgreement(
            presets,
            meter,
            minDate,
            maxDate,
            "Last month",
            lastMonthStart,
            lastMonthEnd);

        return presets;
    }

    private static void AddPresetIfWithinSingleAgreement(
        List<DateRangeQuickPick> presets,
        ImportMeter meter,
        DateOnly minDate,
        DateOnly maxDate,
        string label,
        DateOnly nominalStart,
        DateOnly nominalEnd)
    {
        if (AgilePeriodDateWindow.TryClampRangeToSingleAgreement(meter, nominalStart, nominalEnd, minDate, maxDate)
            is not { } clamped)
        {
            return;
        }

        presets.Add(DateRangeQuickPick.Custom(label, () => ToDateRange(clamped)));
    }

    private static DateRange ToDateRange((DateOnly Start, DateOnly End) range) =>
        new(range.Start.ToDateTime(TimeOnly.MinValue), range.End.ToDateTime(TimeOnly.MinValue));

    private static List<RequestFormMeter> MapRequestFormMeters(Account account)
    {
        var result = new List<RequestFormMeter>();
        foreach (var property in account.Properties)
        {
            var propertySummary = SupplyLabels.FormatPropertySummary(
                property.AddressLine1,
                property.Town,
                property.Postcode);

            foreach (var point in property.ElectricityMeterPoints)
            {
                var isExport = point.IsExport == true;
                var fuel = isExport ? "Export" : "Electricity";
                foreach (var nested in point.Meters)
                {
                    var agreements = point.Agreements.Select(MapAgreement).ToList();
                    var selectable = HasEverHadAgileImport(agreements) && !isExport;
                    result.Add(new RequestFormMeter(
                        point.Mpan,
                        nested.SerialNumber,
                        fuel,
                        isExport,
                        selectable,
                        agreements,
                        propertySummary));
                }
            }

            foreach (var gasPoint in property.GasMeterPoints)
            {
                foreach (var nested in gasPoint.Meters)
                {
                    var agreements = gasPoint.Agreements.Select(MapAgreement).ToList();
                    var selectable = HasEverHadAgileImport(agreements);
                    result.Add(new RequestFormMeter(
                        gasPoint.Mprn,
                        nested.SerialNumber,
                        "Gas",
                        IsExport: false,
                        selectable,
                        agreements,
                        propertySummary));
                }
            }
        }

        return result;
    }

    private static bool HasEverHadAgileImport(IReadOnlyList<MeterAgreement> agreements)
    {
        foreach (var agreement in agreements)
        {
            if (agreement.ParsedTariffCode is { } parsed && AgileTariffRules.IsAgileImport(parsed))
            {
                return true;
            }

            if (AgileTariffRules.TryIsAgileImport(agreement.TariffCode, out _))
            {
                return true;
            }
        }

        return false;
    }

    private static MeterAgreement MapAgreement(TariffAgreement agreement) =>
        new(
            agreement.TariffCode,
            agreement.ParsedTariffCode,
            agreement.ValidFrom,
            agreement.ValidTo);

    private static AgilePeriodRunResult Refusal(ReportOutcome outcome, string message) =>
        new()
        {
            Report = new PeriodCostReport
            {
                Outcome = outcome,
                Message = message,
            },
        };

    private static AgilePeriodRunResult ApiFailureReport(Exception ex)
    {
        var message = ex switch
        {
            OctopusEnergyKrakenException kraken => SafeApiMessage(kraken.Message),
            OctopusEnergyApiException api when api.StatusCode == HttpStatusCode.Unauthorized =>
                "Authentication failed. Check the Octopus dashboard API key.",
            OctopusEnergyApiException api when api.StatusCode == HttpStatusCode.Forbidden =>
                "This API key does not have permission to load the requested data.",
            OctopusEnergyApiException api when api.StatusCode == HttpStatusCode.NotFound =>
                "The requested account or meter could not be found.",
            OctopusEnergyApiException api => SafeApiMessage(api.Detail ?? api.Message),
            OctopusEnergyHttpException http when http.StatusCode == HttpStatusCode.Unauthorized =>
                "Authentication failed. Check the Octopus dashboard API key.",
            OctopusEnergyHttpException http when http.StatusCode == HttpStatusCode.Forbidden =>
                "This API key does not have permission to load the requested data.",
            OctopusEnergyHttpException http when http.StatusCode == HttpStatusCode.NotFound =>
                "The requested account or meter could not be found.",
            OctopusEnergyRequestException request when request.Message.Contains("API key", StringComparison.OrdinalIgnoreCase) =>
                "Authentication failed. Check the Octopus dashboard API key.",
            OctopusEnergyRequestException request => SafeApiMessage(request.Message),
            HttpRequestException => "The Octopus API could not be reached. Check your network connection and try again.",
            _ => "The Octopus API request failed. Try again later.",
        };

        return Refusal(ReportOutcome.ApiFailure, message);
    }

    private static bool IsApiFailure(Exception ex) =>
        ex is OctopusEnergyHttpException
            or OctopusEnergyRequestException
            or OctopusEnergyApiException
            or OctopusEnergyKrakenException
            or HttpRequestException;

    private static bool IsInaccessibleAccount(Exception ex) =>
        ex switch
        {
            OctopusEnergyApiException api => api.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
            OctopusEnergyHttpException http => http.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
            _ => false,
        };

    private static string? FirstPropertySummary(Account account)
    {
        foreach (var property in account.Properties)
        {
            if (property.ElectricityMeterPoints.Count == 0 && property.GasMeterPoints.Count == 0)
            {
                continue;
            }

            return SupplyLabels.FormatPropertySummary(
                property.AddressLine1,
                property.Town,
                property.Postcode);
        }

        return null;
    }

    private static string SafeApiMessage(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "The Octopus API request failed. Try again later.";
        }

        if (raw.Contains("sk_live", StringComparison.Ordinal) || raw.Contains("sk_test", StringComparison.Ordinal))
        {
            return "The Octopus API request failed. Try again later.";
        }

        return raw.Length > 280 ? raw[..280] + "…" : raw;
    }

    private static async Task<List<T>> ToListAsync<T>(
        IAsyncEnumerable<T> source,
        CancellationToken cancellationToken)
    {
        var list = new List<T>();
        await foreach (var item in source.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            list.Add(item);
        }

        return list;
    }
}
