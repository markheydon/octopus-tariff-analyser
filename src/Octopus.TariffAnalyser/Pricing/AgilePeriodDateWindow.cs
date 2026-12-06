using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Tariffs;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Agreement bounds, published-rate trimming, and preset range helpers for the request form.
/// </summary>
public static class AgilePeriodDateWindow
{
    /// <summary>
    /// Returns Agile import agreements on a meter, including agreements that have ended.
    /// </summary>
    public static IReadOnlyList<MeterAgreement> GetAgileImportAgreements(ImportMeter meter)
    {
        ArgumentNullException.ThrowIfNull(meter);
        return meter.Agreements
            .Where(IsAgileImportAgreement)
            .ToList();
    }

    /// <summary>
    /// Returns whether a local date lies inside any Agile import agreement on the meter.
    /// </summary>
    public static bool IsWithinAnyAgileAgreement(ImportMeter meter, DateOnly date)
    {
        foreach (var agreement in GetAgileImportAgreements(meter))
        {
            if (IsDateWithinAgreement(agreement, date))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Earliest selectable local date across Agile agreements on the meter.
    /// </summary>
    public static DateOnly? GetEarliestAgileStart(ImportMeter meter)
    {
        var starts = GetAgileImportAgreements(meter)
            .Select(a => EuropeLondonCalendar.AgreementLocalStart(a.ValidFrom))
            .ToList();
        return starts.Count == 0 ? null : starts.Min();
    }

    /// <summary>
    /// Latest selectable local date across Agile agreements on the meter, or open-ended as today in London.
    /// </summary>
    public static DateOnly GetLatestAgileEnd(ImportMeter meter)
    {
        var ends = GetAgileImportAgreements(meter)
            .Select(a => EuropeLondonCalendar.AgreementLocalEndInclusive(a.ValidTo) ?? EuropeLondonCalendar.Today)
            .ToList();
        return ends.Count == 0 ? EuropeLondonCalendar.Today : ends.Max();
    }

    /// <summary>
    /// Latest end date on or before <paramref name="scanEnd"/> whose days from <paramref name="scanStart"/> are rates-complete.
    /// </summary>
    public static DateOnly? GetLatestFullyPublishedEndDate(
        DateOnly scanStart,
        IReadOnlyList<AgreementDay> agreementDays)
    {
        ArgumentNullException.ThrowIfNull(agreementDays);
        if (agreementDays.Count == 0 || !agreementDays[0].RatesComplete)
        {
            return null;
        }

        DateOnly? latest = null;
        foreach (var day in agreementDays.OrderBy(d => d.Date))
        {
            if (day.Date < scanStart)
            {
                continue;
            }

            if (!day.RatesComplete)
            {
                break;
            }

            latest = day.Date;
        }

        return latest;
    }

    /// <summary>
    /// Computes inclusive min and max selectable dates for one Agile meter, trimmed by latest published day.
    /// </summary>
    public static (DateOnly MinDate, DateOnly MaxDate) GetSelectableBounds(
        ImportMeter meter,
        DateOnly? latestFullyPublishedEnd)
    {
        var min = GetEarliestAgileStart(meter) ?? EuropeLondonCalendar.Today;
        var agreementMax = GetLatestAgileEnd(meter);
        var max = latestFullyPublishedEnd is { } published
            ? (published < agreementMax ? published : agreementMax)
            : agreementMax;
        if (max < min)
        {
            max = min;
        }

        return (min, max);
    }

    /// <summary>
    /// Builds rate completeness per day across every Agile import agreement on the meter,
    /// using the tariff-specific charges that apply on each date.
    /// </summary>
    public static IReadOnlyList<AgreementDay> BuildMergedAgreementDaysForScan(
        ImportMeter meter,
        DateOnly scanStart,
        DateOnly scanEnd,
        IReadOnlyDictionary<string, TariffChargeSets> ratesByTariffCode)
    {
        ArgumentNullException.ThrowIfNull(meter);
        ArgumentNullException.ThrowIfNull(ratesByTariffCode);

        var agileAgreements = GetAgileImportAgreements(meter);
        var days = new List<AgreementDay>();
        for (var date = scanStart; date <= scanEnd; date = date.AddDays(1))
        {
            var covering = agileAgreements.Where(a => IsDateWithinAgreement(a, date)).ToList();
            if (covering.Count != 1
                || !ratesByTariffCode.TryGetValue(covering[0].TariffCode, out var charges))
            {
                days.Add(new AgreementDay(date, 0m, RatesComplete: false));
                continue;
            }

            days.Add(AgreementDayBuilder.Build(date, date, charges.UnitRates, charges.StandingCharges)[0]);
        }

        return days;
    }

    /// <summary>
    /// Unit rates and standing charges fetched for one tariff code.
    /// </summary>
    public sealed record TariffChargeSets(
        IReadOnlyList<TariffCharge> UnitRates,
        IReadOnlyList<TariffCharge> StandingCharges);

    /// <summary>
    /// Returns whether every day in the inclusive range sits in exactly one Agile agreement on the meter.
    /// </summary>
    public static bool RangeWithinSingleAgileAgreement(ImportMeter meter, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            return false;
        }

        return AgreementScopeValidator.TryResolveSingleAgileAgreement(
            meter,
            startDate,
            endDate,
            out _,
            out _);
    }

    /// <summary>
    /// Trims an inclusive range to the picker window and, when needed, to one Agile agreement.
    /// </summary>
    public static (DateOnly Start, DateOnly End)? TryClampRangeToSingleAgreement(
        ImportMeter meter,
        DateOnly start,
        DateOnly end,
        DateOnly minDate,
        DateOnly maxDate)
    {
        ArgumentNullException.ThrowIfNull(meter);
        if (end < start)
        {
            return null;
        }

        start = start < minDate ? minDate : start;
        end = end > maxDate ? maxDate : end;
        if (end < start)
        {
            return null;
        }

        if (RangeWithinSingleAgileAgreement(meter, start, end))
        {
            return (start, end);
        }

        for (var candidateEnd = end; candidateEnd >= start; candidateEnd = candidateEnd.AddDays(-1))
        {
            if (RangeWithinSingleAgileAgreement(meter, start, candidateEnd))
            {
                return (start, candidateEnd);
            }
        }

        for (var candidateStart = start.AddDays(1); candidateStart <= end; candidateStart = candidateStart.AddDays(1))
        {
            if (RangeWithinSingleAgileAgreement(meter, candidateStart, end))
            {
                return (candidateStart, end);
            }
        }

        return null;
    }

    /// <summary>
    /// End date for the custom "Last 7 days" preset: earlier of yesterday and latest published, at least agreement start.
    /// </summary>
    public static DateOnly? GetLastSevenDaysPresetEnd(
        DateOnly agreementStart,
        DateOnly? latestFullyPublishedEnd)
    {
        var cap = latestFullyPublishedEnd is { } published && published < EuropeLondonCalendar.Yesterday
            ? published
            : EuropeLondonCalendar.Yesterday;
        if (cap < agreementStart)
        {
            return null;
        }

        return cap;
    }

    /// <summary>
    /// Builds an inclusive last-seven-days range when the preset applies.
    /// </summary>
    public static (DateOnly Start, DateOnly End)? TryBuildLastSevenDaysRange(
        DateOnly agreementStart,
        DateOnly agreementMax,
        DateOnly? latestFullyPublishedEnd)
    {
        var end = GetLastSevenDaysPresetEnd(agreementStart, latestFullyPublishedEnd);
        if (end is null)
        {
            return null;
        }

        var cappedEnd = end.Value > agreementMax ? agreementMax : end.Value;
        var start = cappedEnd.AddDays(-6);
        if (start < agreementStart)
        {
            start = agreementStart;
        }

        return (start, cappedEnd);
    }

    /// <summary>
    /// End date for presets that may include today when today is inside the agreement and fully published.
    /// </summary>
    public static DateOnly GetPresetEndIncludingTodayWhenPublished(
        ImportMeter meter,
        DateOnly? latestFullyPublishedEnd)
    {
        var (_, max) = GetSelectableBounds(meter, latestFullyPublishedEnd);
        var today = EuropeLondonCalendar.Today;
        if (today <= max
            && IsWithinAnyAgileAgreement(meter, today)
            && latestFullyPublishedEnd is { } published
            && published >= today)
        {
            return today;
        }

        return max;
    }

    private static bool IsAgileImportAgreement(MeterAgreement agreement)
    {
        if (agreement.ParsedTariffCode is { } parsed)
        {
            return AgileTariffRules.IsAgileImport(parsed);
        }

        return AgileTariffRules.TryIsAgileImport(agreement.TariffCode, out _);
    }

    private static bool IsDateWithinAgreement(MeterAgreement agreement, DateOnly date)
    {
        var start = EuropeLondonCalendar.AgreementLocalStart(agreement.ValidFrom);
        var end = EuropeLondonCalendar.AgreementLocalEndInclusive(agreement.ValidTo) ?? DateOnly.MaxValue;
        return date >= start && date <= end;
    }
}
