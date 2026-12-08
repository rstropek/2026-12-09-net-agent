using Microsoft.Extensions.Time.Testing;

namespace TripCurrency.Logic.Tests;

/// <summary>Test-owned rates, so expected values do not change when the seeded rates are updated.</summary>
internal static class TestRates
{
    public static RateTable Table { get; } = new(new DateOnly(2026, 9, 11), new Dictionary<Currency, decimal>
    {
        [Currency.CHF] = 0.9350m,
        [Currency.USD] = 1.1720m,
        [Currency.GBP] = 0.8660m,
        [Currency.JPY] = 172.50m,
        [Currency.CZK] = 24.380m,
        [Currency.THB] = 37.850m,
    });

    /// <summary>A clock <paramref name="daysAfterAsOf"/> days after <see cref="Table"/> was published (two days: fresh).</summary>
    public static FakeTimeProvider Clock(int daysAfterAsOf = 2)
    {
        return new FakeTimeProvider(new DateTimeOffset(Table.AsOf.AddDays(daysAfterAsOf), new TimeOnly(12, 0), TimeSpan.Zero));
    }

    public static CurrencyConverter Converter(BankFee? fee = null, int daysAfterAsOf = 2)
    {
        return new CurrencyConverter(Table, Clock(daysAfterAsOf), fee);
    }

    public static CurrencyCode Code(string code)
    {
        return CurrencyCode.Parse(code);
    }
}
