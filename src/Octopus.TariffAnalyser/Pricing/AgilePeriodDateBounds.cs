using Octopus.TariffAnalyser.Models;
using Octopus.TariffAnalyser.Time;

namespace Octopus.TariffAnalyser.Pricing;

/// <summary>
/// Agreement-derived date picker limits without tariff-rate catalogue reads (FR-021).
/// </summary>
public sealed record AgilePeriodDateBounds(
    bool Known,
    DateOnly? MinDate,
    DateOnly? MaxDate)
{
    private static readonly DateOnly PickerFloor = new(2000, 1, 1);
    private static readonly DateOnly PickerCeiling = new(2100, 12, 31);

    /// <summary>
    /// Builds bounds from Agile import agreements already on the meter.
    /// </summary>
    public static AgilePeriodDateBounds Build(ImportMeter meter)
    {
        ArgumentNullException.ThrowIfNull(meter);
        var agile = AgilePeriodDateWindow.GetAgileImportAgreements(meter);
        if (agile.Count == 0)
        {
            return new AgilePeriodDateBounds(Known: false, MinDate: null, MaxDate: null);
        }

        var starts = agile
            .Select(a => EuropeLondonCalendar.AgreementLocalStart(a.ValidFrom))
            .ToList();
        if (starts.Count == 0)
        {
            return new AgilePeriodDateBounds(Known: false, MinDate: null, MaxDate: null);
        }

        var min = starts.Min();
        DateOnly? max = null;
        if (agile.All(a => a.ValidTo is not null))
        {
            var ends = agile
                .Select(a => EuropeLondonCalendar.AgreementLocalEndInclusive(a.ValidTo)!.Value)
                .ToList();
            max = ends.Max();
        }

        return new AgilePeriodDateBounds(Known: true, MinDate: min, MaxDate: max);
    }

    /// <summary>
    /// Inclusive min and max for <c>BbDateRangePicker</c> when agreement windows are not used.
    /// </summary>
    public (DateOnly PickerMin, DateOnly PickerMax) ToPickerLimits()
    {
        if (!Known)
        {
            return (PickerFloor, PickerCeiling);
        }

        var pickerMin = MinDate ?? PickerFloor;
        var pickerMax = MaxDate ?? PickerCeiling;
        if (pickerMax < pickerMin)
        {
            pickerMax = pickerMin;
        }

        return (pickerMin, pickerMax);
    }

    /// <summary>
    /// Returns whether the customer cannot pick this calendar day.
    /// </summary>
    public bool IsDateDisabled(ImportMeter meter, DateTime dateTime)
    {
        ArgumentNullException.ThrowIfNull(meter);
        if (!Known)
        {
            return false;
        }

        var date = DateOnly.FromDateTime(dateTime.Date);
        var (pickerMin, pickerMax) = ToPickerLimits();
        if (date < pickerMin || date > pickerMax)
        {
            return true;
        }

        return !AgilePeriodDateWindow.IsWithinAnyAgileAgreement(meter, date);
    }
}
