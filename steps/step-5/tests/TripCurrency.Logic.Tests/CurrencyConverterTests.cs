namespace TripCurrency.Logic.Tests;

public class CurrencyConverterTests
{
    [Fact]
    public void FeeDefaultsToZero()
    {
        CurrencyConverter converter = TestRates.Converter();

        Assert.Equal(BankFee.None, converter.Fee);
    }

    [Fact]
    public void ConvertsFromBaseCurrencyWithoutFee()
    {
        Conversion result = TestRates.Converter().Convert(100m, Currency.EUR, Currency.CHF);

        Assert.Equal(93.50m, result.Result);
        Assert.Equal(0m, result.Fee);
        Assert.Equal(0.9350m, result.Rate);
    }

    [Fact]
    public void ConvertsBetweenNonBaseCurrencies()
    {
        // 100 CHF * (1.1720 / 0.9350) = 125.347...
        Conversion result = TestRates.Converter().Convert(100m, Currency.CHF, Currency.USD);

        Assert.Equal(125.35m, result.Result);
    }

    [Fact]
    public void ResultIsRoundedToTargetCurrencyDecimals()
    {
        // 10.33 EUR * 172.50 = 1781.925 JPY, JPY has no minor unit.
        Conversion result = TestRates.Converter().Convert(10.33m, Currency.EUR, Currency.JPY);

        Assert.Equal(1782m, result.Result);
    }

    [Fact]
    public void MidpointsAreRoundedAwayFromZero()
    {
        // 3 EUR * 0.9350 = 2.805 CHF. Banker's rounding (the default of Math.Round) would give 2.80.
        Conversion result = TestRates.Converter().Convert(3m, Currency.EUR, Currency.CHF);

        Assert.Equal(2.81m, result.Result);
    }

    [Fact]
    public void PercentageAndFixedFeeAreDeductedFromSourceAmount()
    {
        Conversion result = TestRates.Converter(new BankFee(Percentage: 2m, FixedAmount: 1m)).Convert(100m, Currency.EUR, Currency.USD);

        Assert.Equal(3m, result.Fee);
        Assert.Equal(113.68m, result.Result); // 97 * 1.1720 = 113.684
    }

    [Fact]
    public void FixedFeeAppliesPerConversion()
    {
        CurrencyConverter converter = TestRates.Converter(new BankFee(FixedAmount: 1.5m));

        Assert.Equal(1.5m, converter.Convert(10m, Currency.EUR, Currency.GBP).Fee);
        Assert.Equal(1.5m, converter.Convert(1000m, Currency.EUR, Currency.GBP).Fee);
    }

    [Fact]
    public void FeeNeverExceedsAmount()
    {
        Conversion result = TestRates.Converter(new BankFee(FixedAmount: 5m)).Convert(2m, Currency.EUR, Currency.USD);

        Assert.Equal(2m, result.Fee);
        Assert.Equal(0m, result.Result);
    }

    [Fact]
    public void NegativeAmountIsRejected()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TestRates.Converter().Convert(-1m, Currency.EUR, Currency.USD));
    }

    [Theory]
    [InlineData("-0.1", "0")]
    [InlineData("100.1", "0")]
    [InlineData("0", "-1")]
    public void InvalidFeeIsRejected(string percentage, string fixedAmount)
    {
        BankFee fee = new(decimal.Parse(percentage, CultureInfo.InvariantCulture), decimal.Parse(fixedAmount, CultureInfo.InvariantCulture));

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TestRates.Converter(fee));
    }

    [Fact]
    public void WithFeeKeepsRatesAndReplacesFee()
    {
        CurrencyConverter original = TestRates.Converter();
        CurrencyConverter converter = original.WithFee(new BankFee(FixedAmount: 1m));

        Assert.Equal(new BankFee(FixedAmount: 1m), converter.Fee);
        Assert.Equal(BankFee.None, original.Fee);
        Assert.Equal(92.57m, converter.Convert(100m, Currency.EUR, Currency.CHF).Result); // 99 * 0.9350 = 92.565
    }

    [Fact]
    public void ConvertByCodeReturnsConvertedWhileRatesAreFresh()
    {
        ConversionResult result = TestRates.Converter().Convert(100m, TestRates.Code("eur"), TestRates.Code("CHF"));

        Converted converted = Assert.IsType<Converted>(result.Value);
        Assert.Equal(93.50m, converted.Conversion.Result);
    }

    [Fact]
    public void ConvertByCodeReturnsStaleRatesWhenRatesAreOld()
    {
        ConversionResult result = TestRates.Converter(daysAfterAsOf: 8).Convert(100m, TestRates.Code("EUR"), TestRates.Code("CHF"));

        StaleRates stale = Assert.IsType<StaleRates>(result.Value);
        Assert.Equal((93.50m, 8), (stale.Conversion.Result, stale.AgeInDays));
    }

    [Theory]
    [InlineData("XYZ", "CHF", "XYZ")]
    [InlineData("EUR", "XYZ", "XYZ")]
    [InlineData("ABC", "XYZ", "ABC")]
    public void ConvertByCodeReturnsUnknownCurrency(string from, string to, string unknown)
    {
        ConversionResult result = TestRates.Converter().Convert(1m, TestRates.Code(from), TestRates.Code(to));

        Assert.Equal(new UnknownCurrency(TestRates.Code(unknown)), result.Value);
    }

    [Fact]
    public void ExposesRateTableLookups()
    {
        CurrencyConverter converter = TestRates.Converter();

        Assert.Equal(Currency.EUR, CurrencyConverter.BaseCurrency);
        Assert.Equal(TestRates.Table.AsOf, converter.RatesAsOf);
        Assert.Equal(TestRates.Table.Currencies, converter.Currencies);
        Assert.Equal(0.9350m, converter.GetRate(Currency.EUR, Currency.CHF));
        Assert.True(converter.TryGetCurrency(TestRates.Code("jpy"), out Currency? currency));
        Assert.Equal(Currency.JPY, currency);
        Assert.False(converter.TryGetCurrency(TestRates.Code("XYZ"), out _));
    }

    [Fact]
    public void ReportsRateAgeAndStaleness()
    {
        CurrencyConverter converter = TestRates.Converter(daysAfterAsOf: 8);

        Assert.Equal(8, converter.RatesAgeInDays);
        Assert.True(converter.RatesAreStale);
    }

    [Fact]
    public void UnknownCurrencyObjectIsRejected()
    {
        _ = Assert.Throws<ArgumentException>(() =>
            TestRates.Converter().Convert(1m, Currency.EUR, new Currency(TestRates.Code("XYZ"), 2)));
    }
}
