namespace TripCurrency.Logic.Tests;

public class QuickConversionsTests
{
    [Fact]
    public void CashAmountsAreTheTypicalNotes()
    {
        Assert.Equal([5m, 10m, 20m, 50m, 100m, 200m], QuickConversions.CashAmounts);
    }

    [Fact]
    public void ConvertsEachCashAmountIntoTripCurrency()
    {
        IReadOnlyList<Conversion> result = QuickConversions.For(TestRates.Converter(), Currency.EUR, Currency.THB);

        Assert.Equal([5m, 10m, 20m, 50m, 100m, 200m], result.Select(static c => c.Amount));
        Assert.Equal([189.25m, 378.50m, 757.00m, 1892.50m, 3785.00m, 7570.00m], result.Select(static c => c.Result));
        Assert.All(result, static c => Assert.Equal((Currency.EUR, Currency.THB), (c.From, c.To)));
    }

    [Fact]
    public void AppliesBankFeeToEachConversion()
    {
        IReadOnlyList<Conversion> result = QuickConversions.For(TestRates.Converter(new BankFee(FixedAmount: 1m)), Currency.EUR, Currency.THB);

        Assert.All(result, static c => Assert.Equal(1m, c.Fee));
        Assert.Equal(151.40m, result[0].Result); // (5 - 1) * 37.85
    }
}
