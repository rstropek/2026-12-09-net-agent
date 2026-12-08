namespace TripCurrency.Logic.Tests;

public class CurrencyCodeTests
{
    [Theory]
    [InlineData("EUR", "EUR")]
    [InlineData("chf", "CHF")]
    [InlineData("xYz", "XYZ")]
    public void ThreeAsciiLettersAreParsedUpperCase(string text, string expected)
    {
        Assert.True(CurrencyCode.TryParse(text, out CurrencyCode code));
        Assert.Equal(expected, code.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("E1R")]
    [InlineData("ÄUR")]
    [InlineData(" EUR")]
    public void AnythingElseIsRejected(string? text)
    {
        Assert.False(CurrencyCode.TryParse(text, out _));
    }

    [Fact]
    public void ParseThrowsForInvalidCodes()
    {
        _ = Assert.Throws<FormatException>(() => CurrencyCode.Parse("EURO"));
    }

    [Fact]
    public void CodesCompareByValue()
    {
        Assert.Equal(CurrencyCode.Parse("eur"), CurrencyCode.Parse("EUR"));
    }
}
