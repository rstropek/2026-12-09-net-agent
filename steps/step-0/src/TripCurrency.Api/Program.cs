var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapStaticAssets();

// Exchange rates: units per 1 EUR
var rates = new Dictionary<string, double>
{
    ["EUR"] = 1.0,
    ["CHF"] = 0.938,
    ["USD"] = 1.165,
    ["GBP"] = 0.872,
    ["JPY"] = 176.4,
    ["CZK"] = 24.21,
    ["THB"] = 38.12,
};
var ratesAsOf = new DateTime(2026, 12, 7);

RatesInfo GetRatesInfo()
{
    var age = (int)(DateTime.Now - ratesAsOf).TotalDays;
    return new RatesInfo(DateOnly.FromDateTime(ratesAsOf), age, age > 7);
}

app.MapGet("/api/rates", () =>
{
    var entries = rates.Select(r => new RateEntry(r.Key, 2, r.Value)).ToList();
    return Results.Ok(new RatesResponse("EUR", GetRatesInfo(), entries));
});

app.MapGet("/api/convert", (string from, string to, double amount, double feePercent = 0, double feeFixed = 0) =>
{
    if (amount < 0)
    {
        return Results.BadRequest("amount must not be negative");
    }

    var rate = rates[to.ToUpper()] / rates[from.ToUpper()];
    var fee = amount * feePercent / 100 + feeFixed;
    var result = Math.Round((amount - fee) * rate, 2);

    return Results.Ok(new ConversionResponse(
        from.ToUpper(), to.ToUpper(), amount, Math.Round(fee, 2), rate, result, GetRatesInfo(),
        result.ToString("N2") + " " + to.ToUpper()));
});

app.MapGet("/api/quick/{currency}", (string currency, double feePercent = 0, double feeFixed = 0) =>
{
    var rate = rates[currency.ToUpper()];
    var conversions = new[] { 5.0, 10, 20, 50, 100, 200 }.Select(amount =>
    {
        var fee = amount * feePercent / 100 + feeFixed;
        var result = Math.Round((amount - fee) * rate, 2);
        return new ConversionResponse("EUR", currency.ToUpper(), amount, Math.Round(fee, 2), rate, result, GetRatesInfo(),
            result.ToString("N2") + " " + currency.ToUpper());
    }).ToList();

    return Results.Ok(new QuickConversionsResponse("EUR", currency.ToUpper(), conversions, GetRatesInfo()));
});

app.MapGet("/api/tip", (double amount, double percent, string currency) =>
{
    var tip = Math.Round(amount * percent / 100);
    return Results.Ok(new TipResponse(currency.ToUpper(), amount, percent, tip, amount + tip));
});

app.MapFallbackToFile("index.html");

app.Run();

record RatesInfo(DateOnly AsOf, int AgeInDays, bool IsStale);
record RateEntry(string Currency, int DecimalPlaces, double PerEuro);
record RatesResponse(string BaseCurrency, RatesInfo Rates, List<RateEntry> Currencies);
record ConversionResponse(string From, string To, double Amount, double Fee, double Rate, double Result, RatesInfo Rates, string Display);
record QuickConversionsResponse(string Home, string Trip, List<ConversionResponse> Conversions, RatesInfo Rates);
record TipResponse(string Currency, double Amount, double Percent, double Tip, double Total);
