namespace Octopus.TariffAnalyser.AgilePeriodCost;

/// <summary>
/// Deterministic Agile period calculator (FR-004 to FR-011, FR-017).
/// </summary>
public sealed class AgilePeriodCalculator : IAgilePeriodCalculator
{
    /// <inheritdoc />
    public PeriodCostResult Calculate(
        AnalysisPeriod period,
        TariffAgreement agreement,
        IReadOnlyList<HalfHourConsumption> consumption,
        IReadOnlyList<TariffChargeRecord> unitRates,
        IReadOnlyList<TariffChargeRecord> standingCharges)
    {
        var consumptionByStart = consumption.ToDictionary(c => c.IntervalStart);
        var scheduled = UkHalfHourSchedule.EnumerateHalfHourStarts(period);

        var matched = new List<MatchedHalfHour>();
        var excluded = new List<ExcludedHalfHour>();
        var missing = new List<MissingHalfHour>();

        var dailyEnergyUnrounded = CreateDailyDecimalDictionary(period);
        var dailyIncludedKwh = CreateDailyDecimalDictionary(period);

        foreach (var intervalStart in scheduled)
        {
            if (!consumptionByStart.TryGetValue(intervalStart, out var reading))
            {
                missing.Add(new MissingHalfHour(intervalStart));
                continue;
            }

            if (reading.RawKwh is not { } rawKwh)
            {
                missing.Add(new MissingHalfHour(intervalStart));
                continue;
            }

            var rate = FindRateForInstant(intervalStart, unitRates);
            if (rate is null)
            {
                excluded.Add(new ExcludedHalfHour(intervalStart, rawKwh));
                continue;
            }

            var roundedKwh = MoneyRounding.RoundKwhHalfToEven(rawKwh);
            var energyPence = roundedKwh * rate.ValueIncVatPence;
            matched.Add(new MatchedHalfHour(intervalStart, roundedKwh, rate.ValueIncVatPence, energyPence));

            var ukDay = UkHalfHourSchedule.GetUkCalendarDate(intervalStart);
            dailyEnergyUnrounded[ukDay] += energyPence;
            dailyIncludedKwh[ukDay] += roundedKwh;
        }

        var energySum = matched.Sum(m => m.EnergyChargePence);
        var energyChargePence = MoneyRounding.RoundPenceHalfAwayFromZero(energySum);
        var includedKwh = matched.Sum(m => m.RoundedKwh);

        var standingSum = SumStandingCharges(period, agreement, standingCharges);
        var standingChargePence = MoneyRounding.RoundPenceHalfAwayFromZero(standingSum);
        var periodTotalPence = energyChargePence + standingChargePence;

        decimal? averageRate = includedKwh > 0
            ? MoneyRounding.RoundDisplayHalfAwayFromZero(energySum / includedKwh, 2)
            : null;

        var matchedCount = matched.Count;
        IReadOnlyDictionary<DateOnly, int>? dailyEnergyCostPence = matchedCount > 0
            ? periodDays(period)
                .ToDictionary(
                    day => day,
                    day => MoneyRounding.RoundPenceHalfAwayFromZero(dailyEnergyUnrounded[day]))
            : null;

        IReadOnlyDictionary<DateOnly, decimal>? dailyKwhRounded = matchedCount > 0
            ? periodDays(period)
                .ToDictionary(
                    day => day,
                    day => MoneyRounding.RoundDisplayHalfAwayFromZero(dailyIncludedKwh[day], 2))
            : null;

        var combinedExcluded = excluded.Count > 0
            ? MoneyRounding.RoundDisplayHalfAwayFromZero(excluded.Sum(e => e.UnroundedKwh), 2)
            : (decimal?)null;

        var noRateSummary = new GapSummary(
            excluded.Count,
            combinedExcluded,
            excluded.Select(e => e.IntervalStart).ToList());

        var missingSummary = new GapSummary(
            missing.Count,
            null,
            missing.Select(m => m.IntervalStart).ToList());

        var hasGaps = excluded.Count > 0 || missing.Count > 0;
        var endDate = period.EndDate;
        var endHasGaps =
            excluded.Any(e => UkHalfHourSchedule.GetUkCalendarDate(e.IntervalStart) == endDate) ||
            missing.Any(m => UkHalfHourSchedule.GetUkCalendarDate(m.IntervalStart) == endDate);

        return new PeriodCostResult(
            noRateSummary,
            missingSummary,
            matchedCount,
            energyChargePence,
            standingChargePence,
            periodTotalPence,
            includedKwh,
            averageRate,
            isIncomplete: hasGaps,
            isCredit: periodTotalPence < 0,
            dailyEnergyCostPence,
            dailyKwhRounded,
            showEndDateUpdatingNote: endHasGaps);
    }

    private static TariffChargeRecord? FindRateForInstant(
        DateTimeOffset intervalStart,
        IReadOnlyList<TariffChargeRecord> unitRates)
    {
        TariffChargeRecord? best = null;
        foreach (var rate in unitRates)
        {
            if (!RateContainsInstant(rate, intervalStart))
            {
                continue;
            }

            if (best is null || rate.ValidFrom > best.ValidFrom)
            {
                best = rate;
            }
        }

        return best;
    }

    private static bool RateContainsInstant(TariffChargeRecord rate, DateTimeOffset instant)
    {
        if (instant < rate.ValidFrom)
        {
            return false;
        }

        return rate.ValidTo is not { } validTo || instant < validTo;
    }

    private static decimal SumStandingCharges(
        AnalysisPeriod period,
        TariffAgreement agreement,
        IReadOnlyList<TariffChargeRecord> standingCharges)
    {
        decimal sum = 0;
        foreach (var day in periodDays(period))
        {
            if (!AgreementCoversCalendarDay(agreement, day))
            {
                continue;
            }

            var midnight = OctopusEnergy.Client.OctopusEnergyTime.AssumeEuropeLondon(
                DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified));
            var rate = FindRateForInstant(midnight, standingCharges);
            if (rate is not null)
            {
                sum += rate.ValueIncVatPence;
            }
        }

        return sum;
    }

    private static bool AgreementCoversCalendarDay(TariffAgreement agreement, DateOnly day)
    {
        var tz = OctopusEnergy.Client.OctopusEnergyTime.EuropeLondon;
        var agreementStart = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(agreement.ValidFrom, tz).DateTime);
        var agreementEnd = agreement.ValidTo is { } validTo
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(validTo, tz).DateTime)
            : DateOnly.MaxValue;

        return agreementStart <= day && agreementEnd >= day;
    }

    private static Dictionary<DateOnly, decimal> CreateDailyDecimalDictionary(AnalysisPeriod period) =>
        periodDays(period).ToDictionary(day => day, _ => 0m);

    private static IEnumerable<DateOnly> periodDays(AnalysisPeriod period)
    {
        var day = period.StartDate;
        while (day <= period.EndDate)
        {
            yield return day;
            day = day.AddDays(1);
        }
    }
}
