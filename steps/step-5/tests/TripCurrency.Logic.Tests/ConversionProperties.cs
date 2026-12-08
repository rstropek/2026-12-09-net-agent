using CsCheck;

namespace TripCurrency.Logic.Tests;

/// <summary>
/// Invariants that must hold for every input, not only the examples above.
/// CsCheck generates thousands of cases and shrinks a failure to the smallest counterexample.
/// </summary>
public class ConversionProperties
{
    private static readonly Gen<Currency> AnyCurrency = Gen.OneOf([.. TestRates.Table.Currencies]);

    /// <summary>Amounts with up to two decimal places between 0 and 1,000,000.</summary>
    private static readonly Gen<decimal> Amount = Gen.Long[0, 100_000_000].Select(static cents => cents / 100m);

    private static readonly Gen<BankFee> Fee =
        Gen.Select(Gen.Int[0, 10_000], Gen.Long[0, 100_000], static (basisPoints, cents) => new BankFee(basisPoints / 100m, cents / 100m));

    [Fact]
    public void FeeIsNeverMoreThanTheAmount()
    {
        Gen.Select(Amount, AnyCurrency, AnyCurrency, Fee).Sample(static (amount, from, to, fee) =>
            TestRates.Converter(fee).Convert(from.Round(amount), from, to) is { } c && c.Fee >= 0m && c.Fee <= c.Amount);
    }

    [Fact]
    public void ResultIsNeverNegative()
    {
        Gen.Select(Amount, AnyCurrency, AnyCurrency, Fee).Sample(static (amount, from, to, fee) =>
            TestRates.Converter(fee).Convert(from.Round(amount), from, to).Result >= 0m);
    }

    [Fact]
    public void ResultHasAtMostTheTargetCurrencysDecimalPlaces()
    {
        Gen.Select(Amount, AnyCurrency, AnyCurrency, Fee).Sample(static (amount, from, to, fee) =>
            TestRates.Converter(fee).Convert(from.Round(amount), from, to) is { } c && to.Round(c.Result) == c.Result);
    }

    [Fact]
    public void RoundingIsIdempotent()
    {
        Gen.Select(Gen.Decimal[-1_000_000m, 1_000_000m], AnyCurrency).Sample(static (value, currency) =>
            currency.Round(currency.Round(value)) == currency.Round(value));
    }

    [Fact]
    public void ConvertingToTheSameCurrencyWithoutFeeKeepsTheAmount()
    {
        Gen.Select(Amount, AnyCurrency).Sample(static (amount, currency) =>
            TestRates.Converter().Convert(currency.Round(amount), currency, currency).Result == currency.Round(amount));
    }
}
