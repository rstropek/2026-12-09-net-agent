using System.Diagnostics.CodeAnalysis;

namespace TripCurrency.Api.Logic;

/// <summary>Bank fee per conversion: a percentage (1.5 means 1.5 %) plus a fixed amount, both in the source currency.</summary>
public sealed record BankFee(decimal Percentage = 0m, decimal FixedAmount = 0m)
{
    public static BankFee None { get; } = new();
}

/// <summary>
/// Converts amounts; the bank fee is deducted from the source amount before the rate is applied.
/// Also the only way callers outside the domain read the underlying <see cref="RateTable"/>.
/// </summary>
public sealed class CurrencyConverter
{
    private readonly RateTable _rates;
    private readonly TimeProvider _time;

    public CurrencyConverter(RateTable rates, TimeProvider time, BankFee? fee = null)
    {
        fee ??= BankFee.None;
        ArgumentOutOfRangeException.ThrowIfNegative(fee.Percentage, nameof(fee));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fee.Percentage, 100m, nameof(fee));
        ArgumentOutOfRangeException.ThrowIfNegative(fee.FixedAmount, nameof(fee));

        _rates = rates;
        _time = time;
        Fee = fee;
    }

    public static Currency BaseCurrency => RateTable.BaseCurrency;

    public BankFee Fee { get; }

    public DateOnly RatesAsOf => _rates.AsOf;

    public int RatesAgeInDays => _rates.AgeInDays(_time);

    public bool RatesAreStale => _rates.IsStale(_time);

    public IEnumerable<Currency> Currencies => _rates.Currencies;

    /// <summary>Same rates and clock, different bank fee.</summary>
    public CurrencyConverter WithFee(BankFee fee)
    {
        return new CurrencyConverter(_rates, _time, fee);
    }

    public bool TryGetCurrency(CurrencyCode code, [NotNullWhen(true)] out Currency? currency)
    {
        return _rates.TryGet(code, out currency);
    }

    public decimal GetRate(Currency from, Currency to)
    {
        return _rates.GetRate(from, to);
    }

    /// <summary>Converts between two codes; unknown codes and stale rates are results, not exceptions.</summary>
    public ConversionResult Convert(decimal amount, CurrencyCode from, CurrencyCode to)
    {
        if (!TryGetCurrency(from, out Currency? source))
        {
            return new UnknownCurrency(from);
        }

        if (!TryGetCurrency(to, out Currency? target))
        {
            return new UnknownCurrency(to);
        }

        Conversion conversion = Convert(amount, source, target);
        return RatesAreStale ? new StaleRates(conversion, RatesAgeInDays) : new Converted(conversion);
    }

    /// <summary>Converts between two currencies the rate table knows.</summary>
    public Conversion Convert(decimal amount, Currency from, Currency to)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        decimal rate = _rates.GetRate(from, to);
        decimal fee = Math.Min(amount, from.Round((amount * Fee.Percentage / 100m) + Fee.FixedAmount));
        decimal result = to.Round((amount - fee) * rate);

        return new Conversion(from, to, amount, fee, rate, result);
    }
}
