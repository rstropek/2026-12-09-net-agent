namespace TripCurrency.Api.Logic;

public static class TipCalculator
{
    /// <summary>Tip as a percentage of the bill (15 means 15 %), rounded to whole units, midpoints away from zero.</summary>
    public static decimal Tip(decimal bill, decimal percentage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bill);
        ArgumentOutOfRangeException.ThrowIfNegative(percentage);

        return Math.Round(bill * percentage / 100m, 0, MidpointRounding.AwayFromZero);
    }
}
