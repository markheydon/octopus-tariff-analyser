using Octopus.TariffAnalyser.Matching;
using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Money;
using Octopus.TariffAnalyser.Time;
using OctopusEnergy.Client.Models.Consumption;
using OctopusEnergy.Client.Models.Products;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Pure orchestration for Agile period cost outcomes and headline figures.
/// </summary>
public static class PeriodCostCalculator
{
    private const string HistoricalLabel = "Historical Agile cost for this meter and range";
    private const string VatBasis = "Including VAT";
    private const string RejectedRangeMessage = "Use whole local calendar dates with the end on or after the start. Standing charge is not prorated for partial ranges.";

    /// <summary>
    /// Calculates period cost from validated inputs without live Octopus calls.
    /// </summary>
    public static PeriodCostReport Calculate(
        AnalysisRequest request,
        ImportMeter meter,
        IReadOnlyList<ConsumptionInterval> consumptionIntervals,
        IReadOnlyList<TariffCharge> unitRates,
        IReadOnlyList<TariffCharge> standingCharges) =>
        CalculateWithSlots(request, meter, consumptionIntervals, unitRates, standingCharges).Report;

    /// <summary>
    /// Calculates period cost and returns classified slots for charts.
    /// </summary>
    public static PeriodCostCalculationResult CalculateWithSlots(
        AnalysisRequest request,
        ImportMeter meter,
        IReadOnlyList<ConsumptionInterval> consumptionIntervals,
        IReadOnlyList<TariffCharge> unitRates,
        IReadOnlyList<TariffCharge> standingCharges)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(meter);
        ArgumentNullException.ThrowIfNull(consumptionIntervals);
        ArgumentNullException.ThrowIfNull(unitRates);
        ArgumentNullException.ThrowIfNull(standingCharges);

        if (!request.TryValidate(out var validationError))
        {
            return Fail(new PeriodCostReport
            {
                Outcome = ReportOutcome.RejectedRange,
                Message = validationError ?? RejectedRangeMessage,
            });
        }

        if (!AgreementScopeValidator.TryResolveSingleAgileAgreement(
                meter,
                request.StartDate,
                request.EndDate,
                out var agreement,
                out var scopeReport))
        {
            return Fail(scopeReport);
        }

        var agreementDays = AgreementDayBuilder.Build(
            request.StartDate,
            request.EndDate,
            unitRates,
            standingCharges);

        if (UnpublishedRatesGate.TryGetRefusal(request.StartDate, request.EndDate, agreementDays, out var unpublishedReport))
        {
            return Fail(unpublishedReport);
        }

        var readingsByStart = consumptionIntervals
            .GroupBy(i => i.IntervalStart)
            .ToDictionary(g => g.Key, g => g.Count());

        var slots = new List<HalfHourSlot>();
        foreach (var slotStart in ExpectedHalfHourSlots.Enumerate(request.StartDate, request.EndDate))
        {
            readingsByStart.TryGetValue(slotStart, out var readingCount);
            var coveringCount = UnitRateCoverage.CountCoveringRates(slotStart, unitRates);
            var classification = HalfHourSlotClassifier.Classify(readingCount, coveringCount);

            decimal? consumption = null;
            if (readingCount == 1)
            {
                var reading = consumptionIntervals.Single(i => i.IntervalStart == slotStart);
                consumption = reading.Consumption;
            }

            decimal? rounded = consumption is not null
                ? ConsumptionRounding.RoundConsumptionKwh(consumption.Value)
                : null;

            decimal? unitRate = coveringCount == 1
                ? UnitRateCoverage.TryGetSingleCoveringCharge(slotStart, unitRates)?.ValueIncVat
                : null;

            slots.Add(new HalfHourSlot
            {
                LocalStart = slotStart,
                ConsumptionKwh = consumption,
                RoundedConsumptionKwh = rounded,
                UnitRateIncVatPence = unitRate,
                Classification = classification,
            });
        }

        var pricedSlots = slots.Where(s => HalfHourSlotClassifier.IsPriced(s.Classification)).ToList();
        var unmatched = slots.Where(s => !HalfHourSlotClassifier.IsPriced(s.Classification)).ToList();

        if (pricedSlots.Count == 0)
        {
            return new PeriodCostCalculationResult(
                new PeriodCostReport
                {
                    Outcome = ReportOutcome.NoPricedHalfHour,
                    Message = BuildNoPricedMessage(unmatched),
                    UnmatchedHalfHourCount = unmatched.Count,
                    UnpricedConsumptionKwh = SumUnpricedConsumption(unmatched),
                    UnmatchedSlots = ToUnmatchedDetails(unmatched),
                },
                slots);
        }

        var pricedConsumption = pricedSlots.Sum(s => s.RoundedConsumptionKwh ?? 0m);
        var unpricedConsumption = SumUnpricedConsumption(unmatched);

        var unroundedCharges = pricedSlots
            .Select(s => PeriodMoneyCalculator.UnroundedSlotChargePence(
                s.RoundedConsumptionKwh ?? 0m,
                s.UnitRateIncVatPence ?? 0m))
            .ToList();

        var roundedEnergyPence = PeriodMoneyCalculator.RoundEnergyCostPence(unroundedCharges);
        var roundedStandingPence = PeriodMoneyCalculator.RoundStandingChargePence(
            agreementDays.Select(d => d.StandingChargeIncVatPence));

        var energyPounds = PeriodMoneyCalculator.PenceToPounds(roundedEnergyPence);
        var standingPounds = PeriodMoneyCalculator.PenceToPounds(roundedStandingPence);
        var periodTotal = PeriodMoneyCalculator.PeriodTotalPounds(roundedEnergyPence, roundedStandingPence);

        var effectiveRate = EffectiveAverageUnitRate.Compute(
            roundedEnergyPence,
            pricedConsumption);

        var isComplete = unmatched.Count == 0;
        return new PeriodCostCalculationResult(
            new PeriodCostReport
            {
                Outcome = isComplete ? ReportOutcome.Complete : ReportOutcome.Incomplete,
                Label = HistoricalLabel,
                VatBasis = VatBasis,
                Coverage = isComplete ? PeriodCoverage.Complete : PeriodCoverage.Incomplete,
                Agreement = new AgreementInfo(
                    agreement!.TariffCode,
                    request.StartDate,
                    request.EndDate),
                PricedConsumptionKwh = pricedConsumption,
                UnpricedConsumptionKwh = unpricedConsumption,
                UnmatchedHalfHourCount = unmatched.Count,
                EnergyCostPounds = energyPounds,
                StandingChargePounds = standingPounds,
                StandingChargeDayCount = agreementDays.Count,
                PeriodTotalPounds = periodTotal,
                EffectiveAverageUnitRatePencePerKwh = effectiveRate,
                UnmatchedSlots = isComplete ? [] : ToUnmatchedDetails(unmatched),
            },
            slots);
    }

    private static PeriodCostCalculationResult Fail(PeriodCostReport report) =>
        new(report, []);

    private static List<UnmatchedSlotDetail> ToUnmatchedDetails(IEnumerable<HalfHourSlot> slots) =>
        slots
            .Select(s => new UnmatchedSlotDetail(s.LocalStart, s.ConsumptionKwh))
            .ToList();

    private static decimal SumUnpricedConsumption(List<HalfHourSlot> unmatched) =>
        unmatched
            .Where(s => s.ConsumptionKwh is not null)
            .Sum(s => ConsumptionRounding.RoundConsumptionKwh(s.ConsumptionKwh!.Value));

    private static string BuildNoPricedMessage(List<HalfHourSlot> unmatched)
    {
        var count = unmatched.Count;
        var unpriced = SumUnpricedConsumption(unmatched);
        return unpriced > 0m
            ? $"No half-hour in this range could be priced. {count} half-hour{(count == 1 ? string.Empty : "s")} unmatched with {unpriced:0.00} kWh left unpriced."
            : $"No half-hour in this range could be priced. {count} half-hour{(count == 1 ? string.Empty : "s")} unmatched.";
    }
}
