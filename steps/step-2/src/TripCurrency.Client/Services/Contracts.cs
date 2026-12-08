namespace TripCurrency.Client.Services;

// Copies of the API's JSON shapes.

public sealed record RatesInfo(DateOnly AsOf, int AgeInDays, bool IsStale);

public sealed record RateEntry(string Currency, int DecimalPlaces, decimal PerEuro);

public sealed record RatesResponse(string BaseCurrency, RatesInfo Rates, IReadOnlyList<RateEntry> Currencies);

public sealed record ConversionResponse(string From, string To, decimal Amount, decimal Fee, decimal Rate, decimal Result, RatesInfo Rates);

public sealed record QuickConversionsResponse(string Home, string Trip, IReadOnlyList<ConversionResponse> Conversions, RatesInfo Rates);
