namespace Octopus.TariffAnalyser.Money;

/// <summary>
/// Consumption rounding before unit rate multiplication.
/// </summary>
public static class ConsumptionRounding
{
    private const int ConsumptionScale = 2;

    /// <summary>
    /// Rounds kWh to 0.01 using half-to-even (banker's rounding).
    /// </summary>
    public static decimal RoundKwh(decimal kilowattHours) =>
        Math.Round(kilowattHours, ConsumptionScale, MidpointRounding.ToEven);

    /// <summary>
    /// Rounds consumption kWh before unit rate multiplication (alias for <see cref="RoundKwh"/>).
    /// </summary>
    public static decimal RoundConsumptionKwh(decimal kilowattHours) => RoundKwh(kilowattHours);
}
