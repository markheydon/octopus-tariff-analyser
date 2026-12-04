namespace Octopus.TariffAnalyser.Money;

/// <summary>
/// Effective average unit rate from displayed period energy cost and priced consumption.
/// </summary>
public static class EffectiveAverageUnitRate
{
    private const int DisplayScale = 2;

    /// <summary>
    /// Computes pence per kWh from penny-rounded energy cost and priced consumption.
    /// Returns null when priced consumption is zero.
    /// </summary>
    public static decimal? Compute(decimal roundedEnergyCostPence, decimal pricedConsumptionKwh)
    {
        if (pricedConsumptionKwh == 0m)
        {
            return null;
        }

        var rate = roundedEnergyCostPence / pricedConsumptionKwh;
        return Math.Round(rate, DisplayScale, MidpointRounding.ToEven);
    }
}
