using System.Net;
using Octopus.TariffAnalyser.AgilePeriodCost;
using Octopus.TariffAnalyser.AgilePeriodCost.Errors;
using OctopusEnergy.Client;
using OctopusEnergy.Client.Models.Accounts;
using OctopusEnergy.Client.Models.Consumption;
using SdkTariffAgreement = OctopusEnergy.Client.Models.Accounts.TariffAgreement;

namespace Octopus.TariffAnalyser.Octopus;

/// <summary>
/// Maps <see cref="IOctopusEnergyClient"/> to domain DTOs without exposing secrets.
/// </summary>
public sealed class OctopusEnergyIntegration : IOctopusEnergyIntegration
{
    private const string ElectricityImportLabel = "Electricity import";
    private const string ElectricityExportLabel = "Electricity export";
    private const string GasLabel = "Gas";
    private const string NeverOnAgileReason = "This meter has never been on Octopus Agile.";

    private readonly IOctopusEnergyClient _client;

    /// <summary>
    /// Creates the integration façade.
    /// </summary>
    public OctopusEnergyIntegration(IOctopusEnergyClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AccountSummary>>> GetAccountsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var viewer = await _client.Viewer.GetViewerAsync(cancellationToken).ConfigureAwait(false);
            var summaries = new List<AccountSummary>();

            foreach (var accountNumber in viewer.AccountNumbers)
            {
                var account = await _client.Accounts.GetAsync(accountNumber, cancellationToken).ConfigureAwait(false);
                var address = FormatPrimaryAddress(account);
                summaries.Add(new AccountSummary(account.Number, address));
            }

            return Result<IReadOnlyList<AccountSummary>>.Success(summaries);
        }
        catch (Exception ex) when (ex is OctopusEnergyApiException or OctopusEnergyHttpException or OctopusEnergyRequestException or OctopusEnergyKrakenException)
        {
            return Result<IReadOnlyList<AccountSummary>>.Failure(MapException(ex));
        }
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<MeterSummary>>> GetMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            var account = await _client.Accounts.GetAsync(accountNumber, cancellationToken).ConfigureAwait(false);
            var meters = new List<MeterSummary>();

            foreach (var property in account.Properties)
            {
                var propertyAddress = FormatPropertyAddress(property);

                foreach (var electricity in property.ElectricityMeterPoints)
                {
                    meters.Add(MapElectricityMeter(electricity, propertyAddress));
                }

                foreach (var gas in property.GasMeterPoints)
                {
                    meters.Add(MapGasMeter(gas, propertyAddress));
                }
            }

            return Result<IReadOnlyList<MeterSummary>>.Success(meters);
        }
        catch (Exception ex) when (ex is OctopusEnergyApiException or OctopusEnergyHttpException or OctopusEnergyRequestException or OctopusEnergyKrakenException)
        {
            return Result<IReadOnlyList<MeterSummary>>.Failure(MapException(ex));
        }
    }

    /// <inheritdoc />
    public async Task<Result<MeterAgreementsSnapshot>> GetElectricityMeterAsync(
        string accountNumber,
        string meterPointIdentifier,
        CancellationToken cancellationToken)
    {
        try
        {
            var electricity = await FindElectricityMeterPointAsync(accountNumber, meterPointIdentifier, cancellationToken)
                .ConfigureAwait(false);
            if (electricity is null)
            {
                return Result<MeterAgreementsSnapshot>.Failure(
                    new AgilePeriodCostError(
                        AgilePeriodCostErrorKind.WrongMeterKind,
                        "That meter was not found on this account.",
                        canRetry: false));
            }

            if (electricity.Meters.Count == 0)
            {
                throw new OctopusEnergyRequestException("No meter serial number is available for this MPAN.");
            }

            if (electricity.Meters.Count > 1)
            {
                return Result<MeterAgreementsSnapshot>.Failure(
                    new AgilePeriodCostError(
                        AgilePeriodCostErrorKind.WrongMeterKind,
                        "This electricity meter has more than one serial number. The tool cannot choose which register to use yet.",
                        canRetry: false));
            }

            var serial = electricity.Meters[0].SerialNumber;

            var agreements = electricity.Agreements.Select(MapAgreement).ToList();
            return Result<MeterAgreementsSnapshot>.Success(
                new MeterAgreementsSnapshot(serial, electricity.IsExport == true, agreements));
        }
        catch (Exception ex) when (ex is OctopusEnergyApiException or OctopusEnergyHttpException or OctopusEnergyRequestException or OctopusEnergyKrakenException)
        {
            return Result<MeterAgreementsSnapshot>.Failure(MapException(ex));
        }
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<HalfHourConsumption>>> GetElectricityConsumptionAsync(
        string accountNumber,
        string meterPointIdentifier,
        string meterSerialNumber,
        AnalysisPeriod period,
        CancellationToken cancellationToken)
    {
        try
        {
            var electricity = await FindElectricityMeterPointAsync(accountNumber, meterPointIdentifier, cancellationToken)
                .ConfigureAwait(false);
            if (electricity is null)
            {
                return Result<IReadOnlyList<HalfHourConsumption>>.Failure(
                    new AgilePeriodCostError(
                        AgilePeriodCostErrorKind.WrongMeterKind,
                        "That meter was not found on this account.",
                        canRetry: false));
            }

            var periodBounds = ToPeriodBounds(period);
            var request = new ConsumptionListRequest
            {
                PeriodFrom = periodBounds.From,
                PeriodTo = periodBounds.To,
            };

            var intervals = new List<ConsumptionInterval>();
            await foreach (var interval in _client.Consumption
                .ListElectricityAsync(electricity, meterSerialNumber, request, cancellationToken)
                .ConfigureAwait(false))
            {
                intervals.Add(interval);
            }

            var byStart = new Dictionary<DateTime, ConsumptionInterval>();
            foreach (var interval in intervals)
            {
                var key = interval.IntervalStart.UtcDateTime;
                if (!byStart.TryAdd(key, interval))
                {
                    return Result<IReadOnlyList<HalfHourConsumption>>.Failure(
                        new AgilePeriodCostError(
                            AgilePeriodCostErrorKind.Unexpected,
                            "We could not prepare your usage for this period. Please try again.",
                            canRetry: true));
                }
            }
            var scheduled = UkHalfHourSchedule.EnumerateHalfHourStarts(period);
            var consumption = scheduled
                .Select(start =>
                {
                    if (!byStart.TryGetValue(start.UtcDateTime, out var interval))
                    {
                        return new HalfHourConsumption(start, null, 0m);
                    }

                    var raw = interval.Consumption;
                    return new HalfHourConsumption(
                        start,
                        raw,
                        raw is { } kwh ? MoneyRounding.RoundKwhHalfToEven(kwh) : 0m);
                })
                .ToList();

            return Result<IReadOnlyList<HalfHourConsumption>>.Success(consumption);
        }
        catch (Exception ex) when (ex is OctopusEnergyApiException or OctopusEnergyHttpException or OctopusEnergyRequestException or OctopusEnergyKrakenException)
        {
            return Result<IReadOnlyList<HalfHourConsumption>>.Failure(MapException(ex));
        }
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TariffChargeRecord>>> GetStandardUnitRatesAsync(
        string tariffCode,
        AnalysisPeriod period,
        CancellationToken cancellationToken)
    {
        try
        {
            var parsed = TariffCode.Parse(tariffCode);
            var bounds = ToChargeListBounds(period);
            var request = new OctopusEnergy.Client.Models.Products.TariffChargeListRequest
            {
                PeriodFrom = bounds.From,
                PeriodTo = bounds.To,
            };

            var charges = new List<TariffChargeRecord>();
            await foreach (var charge in _client.TariffRates
                .ListStandardUnitRatesAsync(parsed, request, cancellationToken)
                .ConfigureAwait(false))
            {
                charges.Add(MapCharge(charge));
            }

            return Result<IReadOnlyList<TariffChargeRecord>>.Success(charges);
        }
        catch (Exception ex) when (ex is OctopusEnergyApiException or OctopusEnergyHttpException or OctopusEnergyRequestException or OctopusEnergyKrakenException)
        {
            return Result<IReadOnlyList<TariffChargeRecord>>.Failure(MapException(ex));
        }
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TariffChargeRecord>>> GetStandingChargesAsync(
        string tariffCode,
        AnalysisPeriod period,
        CancellationToken cancellationToken)
    {
        try
        {
            var parsed = TariffCode.Parse(tariffCode);
            var bounds = ToChargeListBounds(period);
            var request = new OctopusEnergy.Client.Models.Products.TariffChargeListRequest
            {
                PeriodFrom = bounds.From,
                PeriodTo = bounds.To,
            };

            var charges = new List<TariffChargeRecord>();
            await foreach (var charge in _client.TariffRates
                .ListStandingChargesAsync(parsed, request, cancellationToken)
                .ConfigureAwait(false))
            {
                charges.Add(MapCharge(charge));
            }

            return Result<IReadOnlyList<TariffChargeRecord>>.Success(charges);
        }
        catch (Exception ex) when (ex is OctopusEnergyApiException or OctopusEnergyHttpException or OctopusEnergyRequestException or OctopusEnergyKrakenException)
        {
            return Result<IReadOnlyList<TariffChargeRecord>>.Failure(MapException(ex));
        }
    }

    private async Task<ElectricityMeterPoint?> FindElectricityMeterPointAsync(
        string accountNumber,
        string meterPointIdentifier,
        CancellationToken cancellationToken)
    {
        var account = await _client.Accounts.GetAsync(accountNumber, cancellationToken).ConfigureAwait(false);
        foreach (var property in account.Properties)
        {
            foreach (var electricity in property.ElectricityMeterPoints)
            {
                if (string.Equals(electricity.Mpan, meterPointIdentifier, StringComparison.Ordinal))
                {
                    return electricity;
                }
            }
        }

        return null;
    }

    private static MeterSummary MapElectricityMeter(ElectricityMeterPoint meter, string propertyAddress)
    {
        var isExport = meter.IsExport == true;
        var label = isExport ? ElectricityExportLabel : ElectricityImportLabel;
        var agileAgreements = meter.Agreements.Where(a => AgileTariffDetection.IsAgileImportTariffCode(a.TariffCode)).ToList();
        var canCost = !isExport && agileAgreements.Count > 0;
        var selectable = canCost;
        string? reason = null;
        if (isExport)
        {
            reason = "This question is only for electricity import on Agile.";
        }
        else if (!canCost)
        {
            reason = NeverOnAgileReason;
        }

        return new MeterSummary(
            meter.Mpan,
            label,
            propertyAddress,
            canCost,
            selectable,
            reason);
    }

    private static MeterSummary MapGasMeter(GasMeterPoint meter, string propertyAddress) =>
        new(
            meter.Mprn,
            GasLabel,
            propertyAddress,
            CanCostAgileImport: false,
            IsSelectableForAgileCost: false,
            IneligibleReason: "This question is only for electricity import on Agile.");

    private static AgilePeriodCost.TariffAgreement MapAgreement(SdkTariffAgreement agreement) =>
        new(
            agreement.TariffCode,
            agreement.ValidFrom,
            agreement.ValidTo,
            AgileTariffDetection.IsAgileImportTariffCode(agreement.TariffCode));

    private static TariffChargeRecord MapCharge(OctopusEnergy.Client.Models.Products.TariffCharge charge) =>
        new(
            charge.ValueIncVat,
            charge.ValidFrom,
            charge.ValidTo);

    private static string? FormatPrimaryAddress(Account account)
    {
        if (account.Properties.Count == 0)
        {
            return null;
        }

        return FormatPropertyAddress(account.Properties[0]);
    }

    private static string FormatPropertyAddress(AccountProperty property)
    {
        var parts = new[]
        {
            property.AddressLine1,
            property.AddressLine2,
            property.AddressLine3,
            property.Town,
            property.County,
            property.Postcode,
        }.Where(static part => !string.IsNullOrWhiteSpace(part));

        return string.Join(", ", parts);
    }

    private static (DateTimeOffset From, DateTimeOffset To) ToPeriodBounds(AnalysisPeriod period)
    {
        var from = OctopusEnergyTime.AssumeEuropeLondon(
            DateTime.SpecifyKind(period.StartDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified));
        var toExclusive = OctopusEnergyTime.AssumeEuropeLondon(
            DateTime.SpecifyKind(period.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified));
        return (from, toExclusive);
    }

    private static (DateTimeOffset From, DateTimeOffset To) ToChargeListBounds(AnalysisPeriod period) =>
        ToPeriodBounds(period);

    private static AgilePeriodCostError MapException(Exception ex)
    {
        if (ex is OctopusEnergyApiException apiEx)
        {
            return apiEx switch
            {
                _ when IsAccessDenied(apiEx) => new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.AccessDenied,
                    "We could not open your Octopus accounts with your access. Check your access is set up to open your accounts and try again.",
                    canRetry: true,
                    useNeutralAccessWording: true),
                _ => new AgilePeriodCostError(
                    AgilePeriodCostErrorKind.SupplierUnavailable,
                    "Octopus could not return the data needed just now. Please try again.",
                    canRetry: true),
            };
        }

        if (ex is OctopusEnergyHttpException httpEx && IsAccessDenied(httpEx))
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.AccessDenied,
                "We could not open your Octopus accounts with your access. Check your access is set up to open your accounts and try again.",
                canRetry: true,
                useNeutralAccessWording: true);
        }

        if (ex is OctopusEnergyHttpException or OctopusEnergyKrakenException)
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.SupplierUnavailable,
                "Octopus could not return the data needed just now. Please try again.",
                canRetry: true);
        }

        if (ex is OctopusEnergyRequestException)
        {
            return new AgilePeriodCostError(
                AgilePeriodCostErrorKind.Unexpected,
                "Something went wrong while preparing your Agile cost. Please try again.",
                canRetry: true);
        }

        return new AgilePeriodCostError(
            AgilePeriodCostErrorKind.Unexpected,
            "Something went wrong while preparing your Agile cost. Please try again.",
            canRetry: true);
    }

    private static bool IsAccessDenied(OctopusEnergyApiException ex) =>
        ex is { } && TryGetStatusCode(ex, out var code) && code is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

    private static bool IsAccessDenied(OctopusEnergyHttpException ex) =>
        ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

    private static bool TryGetStatusCode(OctopusEnergyApiException ex, out HttpStatusCode code)
    {
        var property = ex.GetType().GetProperty("StatusCode");
        if (property?.GetValue(ex) is HttpStatusCode status)
        {
            code = status;
            return true;
        }

        code = default;
        return false;
    }
}
