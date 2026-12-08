namespace TripCurrency.Api.Logic;

public sealed record Conversion(Currency From, Currency To, decimal Amount, decimal Fee, decimal Rate, decimal Result);

/// <summary>Converted with fresh rates.</summary>
public sealed record Converted(Conversion Conversion);

/// <summary>Converted, but the rates are older than <see cref="RateTable.StaleAfterDays"/> days. Callers must warn the user.</summary>
public sealed record StaleRates(Conversion Conversion, int AgeInDays);

/// <summary>The code is well-formed, but the rate table does not know it.</summary>
public sealed record UnknownCurrency(CurrencyCode Code);

/// <summary>Every outcome of a conversion. A <c>switch</c> over it must handle all three cases (CS8509).</summary>
public readonly union ConversionResult(Converted, UnknownCurrency, StaleRates);
