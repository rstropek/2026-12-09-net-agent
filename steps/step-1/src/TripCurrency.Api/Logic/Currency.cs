namespace TripCurrency.Api.Logic;

/// <summary>An ISO 4217 currency and the number of decimal places its amounts are rounded to.</summary>
public sealed record Currency(CurrencyCode Code, int DecimalPlaces)
{
    public static readonly Currency EUR = new(CurrencyCode.Parse("EUR"), 2);
    public static readonly Currency CHF = new(CurrencyCode.Parse("CHF"), 2);
    public static readonly Currency USD = new(CurrencyCode.Parse("USD"), 2);
    public static readonly Currency GBP = new(CurrencyCode.Parse("GBP"), 2);
    public static readonly Currency JPY = new(CurrencyCode.Parse("JPY"), 0);
    public static readonly Currency CZK = new(CurrencyCode.Parse("CZK"), 2);
    public static readonly Currency THB = new(CurrencyCode.Parse("THB"), 2);

    /// <summary>Rounds to the currency's decimal places, midpoints away from zero (commercial rounding).</summary>
    public decimal Round(decimal amount)
    {
        return Math.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);
    }

    public override string ToString()
    {
        return Code.Value;
    }
}
