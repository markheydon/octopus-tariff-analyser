using Octopus.TariffAnalyser.AgilePeriodCost;
using OctopusEnergy.Client;

namespace Octopus.TariffAnalyser.Tests.AgilePeriodCost;

internal static class AgilePeriodCalculatorTestSupport
{
    internal const string AgileTariffCode = "E-1R-AGILE-23-02-27";

    internal static DateTimeOffset UkMidnight(DateOnly date) =>
        OctopusEnergyTime.AssumeEuropeLondon(
            DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified));

    /// <summary>Exclusive agreement end at UK midnight immediately after the last covered day.</summary>
    internal static DateTimeOffset ExclusiveAgreementValidTo(DateOnly lastCoveredDay) =>
        UkMidnight(lastCoveredDay.AddDays(1));

    internal static AnalysisPeriod SingleUkDay(DateOnly day) => new(day, day);

    internal static TariffAgreement OpenAgileAgreement(DateOnly coverFrom) =>
        new(
            AgileTariffCode,
            UkMidnight(coverFrom),
            null,
            IsAgileImport: true);

    internal static TariffChargeRecord UnitRateForPeriod(AnalysisPeriod period, decimal pencePerKwh) =>
        new(pencePerKwh, UkMidnight(period.StartDate), UkMidnight(period.EndDate.AddDays(1)));

    internal static TariffChargeRecord StandingChargeForPeriod(AnalysisPeriod period, decimal pencePerDay) =>
        new(pencePerDay, UkMidnight(period.StartDate), UkMidnight(period.EndDate.AddDays(1)));

    internal static List<HalfHourConsumption> AllZeroConsumption(AnalysisPeriod period)
    {
        var scheduled = UkHalfHourSchedule.EnumerateHalfHourStarts(period);
        return scheduled
            .Select(start => new HalfHourConsumption(start, 0m, 0m))
            .ToList();
    }

    internal static void SetConsumption(
        IList<HalfHourConsumption> readings,
        DateTimeOffset intervalStart,
        decimal rawKwh)
    {
        for (var i = 0; i < readings.Count; i++)
        {
            if (readings[i].IntervalStart != intervalStart)
            {
                continue;
            }

            var rounded = decimal.Round(rawKwh, 2, MidpointRounding.ToEven);
            readings[i] = new HalfHourConsumption(intervalStart, rawKwh, rounded);
            return;
        }

        throw new InvalidOperationException($"Interval {intervalStart} is not in the scheduled period.");
    }

    internal static DateOnly UkYesterday() =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, OctopusEnergyTime.EuropeLondon).Date)
            .AddDays(-1);
}
