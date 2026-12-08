using Microsoft.Extensions.Time.Testing;

namespace TripCurrency.Logic.Tests;

public class RateTableTests
{
    [Fact]
    public void SeededTableUsesEURAsBaseWithRateOne()
    {
        Assert.Equal(Currency.EUR, RateTable.BaseCurrency);
        Assert.Equal(1m, RateTable.Seeded.GetRate(Currency.EUR, Currency.EUR));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("CHF")]
    [InlineData("USD")]
    [InlineData("GBP")]
    [InlineData("JPY")]
    [InlineData("CZK")]
    [InlineData("THB")]
    public void SeededTableContainsRequiredCurrencies(string code)
    {
        Assert.Contains(RateTable.Seeded.Currencies, c => c.Code.Value == code);
    }

    [Fact]
    public void SeededRatesAreFreshDuringTheWorkshop()
    {
        FakeTimeProvider workshopDay = new(new DateTimeOffset(2026, 12, 9, 17, 0, 0, TimeSpan.FromHours(1)));

        Assert.False(RateTable.Seeded.IsStale(workshopDay));
    }

    [Fact]
    public void TryGetFindsKnownCurrency()
    {
        Assert.True(TestRates.Table.TryGet(TestRates.Code("thb"), out Currency? currency));
        Assert.Equal(Currency.THB, currency);
    }

    [Fact]
    public void TryGetReturnsFalseForUnknownCurrency()
    {
        Assert.False(TestRates.Table.TryGet(TestRates.Code("XYZ"), out Currency? currency));
        Assert.Null(currency);
    }

    [Fact]
    public void GetRateCrossesViaEUR()
    {
        RateTable table = new(new DateOnly(2026, 1, 1), new Dictionary<Currency, decimal>
        {
            [Currency.CHF] = 0.8m,
            [Currency.USD] = 1.2m,
        });

        Assert.Equal(1.5m, table.GetRate(Currency.CHF, Currency.USD));
        Assert.Equal(1.25m, table.GetRate(Currency.CHF, Currency.EUR));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RatesMustBePositive(int rate)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RateTable(new DateOnly(2026, 1, 1), new Dictionary<Currency, decimal> { [Currency.USD] = rate }));
    }

    [Fact]
    public void EURRateOtherThanOneIsRejected()
    {
        _ = Assert.Throws<ArgumentException>(() =>
            new RateTable(new DateOnly(2026, 1, 1), new Dictionary<Currency, decimal> { [Currency.EUR] = 2m }));
    }

    [Theory]
    [InlineData("2026-09-11T00:00:00Z", 0, false)]
    [InlineData("2026-09-18T23:59:59Z", 7, false)]
    [InlineData("2026-09-19T00:00:00Z", 8, true)]
    [InlineData("2026-10-01T12:00:00Z", 20, true)]
    public void RatesOlderThanSevenDaysAreStale(string now, int expectedAge, bool expectedStale)
    {
        FakeTimeProvider time = new(DateTimeOffset.Parse(now, CultureInfo.InvariantCulture));

        Assert.Equal(expectedAge, TestRates.Table.AgeInDays(time));
        Assert.Equal(expectedStale, TestRates.Table.IsStale(time));
    }

    [Fact]
    public void StalenessUsesUTCDateRegardlessOfOffset()
    {
        // 2026-09-19 01:00 in UTC+02:00 is still 2026-09-18 in UTC.
        FakeTimeProvider time = new(new DateTimeOffset(2026, 9, 19, 1, 0, 0, TimeSpan.FromHours(2)));

        Assert.False(TestRates.Table.IsStale(time));
    }
}
