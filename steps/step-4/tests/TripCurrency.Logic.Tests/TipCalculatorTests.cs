namespace TripCurrency.Logic.Tests;

public class TipCalculatorTests
{
    [Theory]
    [InlineData("47.50", "15", 7)]     // 7.125
    [InlineData("50", "15", 8)]        // 7.5, midpoint away from zero
    [InlineData("1830", "10", 183)]    // whole JPY
    [InlineData("64.90", "12.5", 8)]   // 8.1125
    [InlineData("100", "0", 0)]
    [InlineData("0", "20", 0)]
    public void TipIsPercentageOfBillRoundedToWholeUnits(string bill, string percentage, int expected)
    {
        Assert.Equal(expected, TipCalculator.Tip(Parse(bill), Parse(percentage)));
    }

    [Theory]
    [InlineData("-1", "10")]
    [InlineData("10", "-1")]
    public void NegativeInputIsRejected(string bill, string percentage)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TipCalculator.Tip(Parse(bill), Parse(percentage)));
    }

    private static decimal Parse(string value)
    {
        return decimal.Parse(value, CultureInfo.InvariantCulture);
    }
}
