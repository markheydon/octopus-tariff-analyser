using System.Net;
using Octopus.TariffAnalyser.Metering;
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
                    var meters = MapSupplyMeters(account);
                    var selectable = meters.Any(MeterSelectability.IsSelectableImportElectricity);
                    var summary = FirstImportPropertySummary(account);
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

            if (accounts.TrueForAll(a => !a.IsSelectable))
            {
                return new AccountDiscovery
                {
                    Accounts = accounts,
                    BlockingReport = NoAgileAgreementReport(),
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
    /// Lists import meters for an account.
    /// </summary>
    public async Task<MeterDiscovery> DiscoverMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var account = await client.Accounts.GetAsync(accountNumber, cancellationToken).ConfigureAwait(false);
            var meters = MapSupplyMeters(account);
            if (meters.Count == 0)
            {
                return new MeterDiscovery
                {
                    BlockingReport = Refusal(ReportOutcome.NoImportMeter, "No meters were found on this account.").Report,
                };
            }

            if (!meters.Any(MeterSelectability.IsSelectableImportElectricity))
            {
                return new MeterDiscovery
                {
                    ImportMeters = meters,
                    BlockingReport = NoAgileAgreementReport(),
                };
            }

            return new MeterDiscovery { ImportMeters = meters };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return new MeterDiscovery { BlockingReport = ApiFailureReport(ex).Report };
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
            var meters = MapSupplyMeters(account);
            var meter = meters.FirstOrDefault(m =>
                m.Mpan == request.Mpan && m.SerialNumber == request.MeterSerialNumber);

            if (meter is null)
            {
                return Refusal(ReportOutcome.NoImportMeter, "The selected meter was not found on this account.");
            }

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

            var pricedSlots = calculation.Slots
                .Where(s => Matching.HalfHourSlotClassifier.IsPriced(s.Classification))
                .ToList();

            var dailyBars = pricedSlots.Count > 0
                ? ReportChartSeries.BuildDailyEnergyBars(
                    request.StartDate,
                    request.EndDate,
                    pricedSlots)
                : [];

            return new AgilePeriodRunResult
            {
                Report = calculation.Report,
                Slots = calculation.Slots,
                DailyBars = dailyBars,
            };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return ApiFailureReport(ex);
        }
    }

    /// <summary>
    /// Loads FR-021 date bounds and presets for a selectable import meter.
    /// </summary>
    public async Task<ReportDateSelection?> LoadDateSelectionAsync(
        string accountNumber,
        ImportMeter meter,
        CancellationToken cancellationToken = default)
    {
        if (!MeterSelectability.IsSelectableImportElectricity(meter))
        {
            return null;
        }

        try
        {
            var segments = AgileAgreementSegments.Build(meter);
            if (segments.Count == 0)
            {
                return null;
            }

            var londonToday = EuropeLondonClock.Today;
            var ratesComplete = new Dictionary<DateOnly, bool>();

            foreach (var agreement in meter.Agreements.Where(IsAgileImportAgreement))
            {
                var segmentStart = EuropeLondonClock.ToLondonDate(agreement.ValidFrom);
                var segmentEnd = agreement.ValidTo is { } validTo
                    ? EuropeLondonClock.ToLondonDate(validTo).AddDays(-1)
                    : londonToday;
                if (segmentEnd > londonToday)
                {
                    segmentEnd = londonToday;
                }

                if (segmentEnd < segmentStart)
                {
                    continue;
                }

                var tariff = agreement.ParsedTariffCode
                    ?? TariffCode.Parse(agreement.TariffCode);
                var chargeRequest = new TariffChargeListRequest
                {
                    PeriodFrom = AnalysisPeriod.RangeStartInstant(segmentStart),
                    PeriodTo = AnalysisPeriod.RangeEndExclusiveInstant(segmentEnd),
                };

                var unitRates = await ToListAsync(
                    client.TariffRates.ListStandardUnitRatesAsync(tariff, chargeRequest, cancellationToken),
                    cancellationToken).ConfigureAwait(false);

                foreach (var (date, complete) in ReportDateBounds.RatesCompleteByDate(
                             segmentStart,
                             segmentEnd,
                             unitRates))
                {
                    ratesComplete[date] = complete;
                }
            }

            var bounds = new ReportDateBounds(meter, segments, ratesComplete, londonToday);
            return new ReportDateSelection
            {
                Bounds = bounds,
                Presets = ReportDatePresetBuilder.Build(bounds),
            };
        }
        catch (Exception ex) when (IsApiFailure(ex))
        {
            return null;
        }
    }

    private static List<ImportMeter> MapSupplyMeters(Account account)
    {
        var result = new List<ImportMeter>();
        foreach (var property in account.Properties)
        {
            var propertySummary = SupplyLabels.FormatPropertySummary(
                property.AddressLine1,
                property.Town,
                property.Postcode);

            foreach (var point in property.ElectricityMeterPoints)
            {
                var isExport = point.IsExport == true;
                foreach (var nested in point.Meters)
                {
                    var agreements = point.Agreements
                        .Select(MapAgreement)
                        .ToList();

                    result.Add(new ImportMeter(
                        point.Mpan,
                        nested.SerialNumber,
                        agreements,
                        propertySummary,
                        SupplyFuel.Electricity,
                        isExport));
                }
            }

            foreach (var point in property.GasMeterPoints)
            {
                if (string.IsNullOrWhiteSpace(point.Mprn))
                {
                    continue;
                }

                foreach (var nested in point.Meters)
                {
                    var agreements = point.Agreements
                        .Select(MapAgreement)
                        .ToList();

                    result.Add(new ImportMeter(
                        point.Mprn,
                        nested.SerialNumber,
                        agreements,
                        propertySummary,
                        SupplyFuel.Gas));
                }
            }
        }

        return result;
    }

    private static bool IsAgileImportAgreement(MeterAgreement agreement)
    {
        if (agreement.ParsedTariffCode is { } parsed)
        {
            return AgileTariffRules.IsAgileImport(parsed);
        }

        return AgileTariffRules.TryIsAgileImport(agreement.TariffCode, out _);
    }

    private static PeriodCostReport NoAgileAgreementReport() =>
        new()
        {
            Outcome = ReportOutcome.NoAgileImportAgreement,
            Message = "No Agile import agreement is available on any meter you can see. This slice only prices historical Agile import electricity.",
        };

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

    private static string? FirstImportPropertySummary(Account account)
    {
        foreach (var property in account.Properties)
        {
            if (!property.ElectricityMeterPoints.Any(p => p.IsExport != true))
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
