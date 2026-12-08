namespace TripCurrency.Api.Logic;

public static class QuickConversions
{
    public static IReadOnlyList<decimal> CashAmounts { get; } = [5m, 10m, 20m, 50m, 100m, 200m];

    /// <summary>Converts each typical cash amount from the home currency into the trip currency.</summary>
    public static IReadOnlyList<Conversion> For(CurrencyConverter converter, Currency home, Currency trip)
    {
        return [.. CashAmounts.Select(amount => converter.Convert(amount, home, trip))];
    }
}
