namespace TripCurrency.Api;

/// <summary>Age of the rate table the response was computed with.</summary>
public sealed record RatesInfo(DateOnly AsOf, int AgeInDays, bool IsStale);

public sealed record RateEntry(string Currency, int DecimalPlaces, decimal PerEuro);

public sealed record RatesResponse(string BaseCurrency, RatesInfo Rates, IReadOnlyList<RateEntry> Currencies);

public sealed record ConversionResponse(string From, string To, decimal Amount, decimal Fee, decimal Rate, decimal Result, RatesInfo Rates, string Display);

public sealed record QuickConversionsResponse(string Home, string Trip, IReadOnlyList<ConversionResponse> Conversions, RatesInfo Rates);

public sealed record TipResponse(string Currency, decimal Amount, decimal Percent, decimal Tip, decimal Total);
