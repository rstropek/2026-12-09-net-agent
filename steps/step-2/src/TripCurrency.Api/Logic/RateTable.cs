using System.Diagnostics.CodeAnalysis;

namespace TripCurrency.Api.Logic;

/// <summary>Exchange rates relative to EUR (units of a currency per 1 EUR), valid as of a given date.</summary>
public sealed class RateTable
{
    public const int StaleAfterDays = 7;

    private readonly Dictionary<CurrencyCode, (Currency Currency, decimal PerEuro)> _rates;

    public RateTable(DateOnly asOf, IEnumerable<KeyValuePair<Currency, decimal>> ratesPerEuro)
    {
        AsOf = asOf;
        _rates = new()
        {
            [Currency.EUR.Code] = (Currency.EUR, 1m),
        };

        foreach ((Currency currency, decimal perEuro) in ratesPerEuro)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(perEuro);
            if (currency.Code == Currency.EUR.Code && perEuro != 1m)
            {
                throw new ArgumentException("The EUR base rate must be 1.", nameof(ratesPerEuro));
            }

            _rates[currency.Code] = (currency, perEuro);
        }
    }

    public static Currency BaseCurrency => Currency.EUR;

    public DateOnly AsOf { get; }

    public IEnumerable<Currency> Currencies => _rates.Values.Select(static r => r.Currency);

    /// <summary>Illustrative seed rates, not live market data. Fresh until 14 Dec 2026, stale from 15 Dec 2026.</summary>
    public static RateTable Seeded { get; } = new(new DateOnly(2026, 12, 7), new Dictionary<Currency, decimal>
    {
        [Currency.CHF] = 0.9380m,
        [Currency.USD] = 1.1650m,
        [Currency.GBP] = 0.8720m,
        [Currency.JPY] = 176.40m,
        [Currency.CZK] = 24.210m,
        [Currency.THB] = 38.120m,
    });

    public bool TryGet(CurrencyCode code, [NotNullWhen(true)] out Currency? currency)
    {
        currency = _rates.TryGetValue(code, out (Currency Currency, decimal PerEuro) entry) ? entry.Currency : null;
        return currency is not null;
    }

    /// <summary>Units of <paramref name="to"/> for one unit of <paramref name="from"/>, crossed via EUR.</summary>
    public decimal GetRate(Currency from, Currency to)
    {
        return PerEuro(to) / PerEuro(from);
    }

    /// <summary>Rates are stale when more than <see cref="StaleAfterDays"/> days older than today (UTC).</summary>
    public bool IsStale(TimeProvider timeProvider)
    {
        return AgeInDays(timeProvider) > StaleAfterDays;
    }

    public int AgeInDays(TimeProvider timeProvider)
    {
        return DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).DayNumber - AsOf.DayNumber;
    }

    private decimal PerEuro(Currency currency)
    {
        return _rates.TryGetValue(currency.Code, out (Currency Currency, decimal PerEuro) entry)
            ? entry.PerEuro
            : throw new ArgumentException($"Unknown currency '{currency.Code}'.", nameof(currency));
    }
}
