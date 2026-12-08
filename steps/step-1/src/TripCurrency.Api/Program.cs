using TripCurrency.Api;
using TripCurrency.Api.Logic;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddSingleton(new CurrencyConverter(RateTable.Seeded));

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsProduction())
{
    _ = app.MapOpenApi();
}

// Serves the referenced TripCurrency.Client WebAssembly app from the same origin as the API.
app.MapStaticAssets();

app.MapTripCurrencyEndpoints();

app.MapFallbackToFile("index.html");

app.Run();
