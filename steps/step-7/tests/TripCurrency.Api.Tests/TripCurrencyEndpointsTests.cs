using System.Net;
using System.Text.Json;

using TripCurrency.Contracts;

namespace TripCurrency.Api.Tests;

public sealed class TripCurrencyEndpointsTests : IClassFixture<TripCurrencyApiFactory>
{
    private readonly TripCurrencyApiFactory _factory;
    private readonly HttpClient _client;

    public TripCurrencyEndpointsTests(TripCurrencyApiFactory factory)
    {
        _factory = factory;
        // The fixture is shared by this class's tests; SetUtcNow cannot go back in time, AdjustTime can.
        _factory.Time.AdjustTime(TripCurrencyApiFactory.FreshNow);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task RatesListsEveryCurrencyPerEuroAndAreFreshTwoDaysAfterAsOf()
    {
        RatesResponse? response = await _client.GetFromJsonAsync<RatesResponse>(Relative("/api/rates"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal("EUR", response.BaseCurrency);
        Assert.Equal(new RatesInfo(new DateOnly(2026, 3, 1), 2, false), response.Rates);
        Assert.Equal(
            [new RateEntry("CHF", 2, 0.8m), new RateEntry("EUR", 2, 1m), new RateEntry("JPY", 0, 160m), new RateEntry("USD", 2, 1.2m)],
            response.Currencies.OrderBy(entry => entry.Currency, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(7, 23, false)]
    [InlineData(8, 0, true)]
    public async Task RatesAreStaleOnlyWhenMoreThanSevenDaysOld(int daysAfterAsOf, int hour, bool expectedStale)
    {
        _factory.Time.SetUtcNow(TripCurrencyApiFactory.At(daysAfterAsOf, new TimeOnly(hour, 59)));

        RatesResponse? response = await _client.GetFromJsonAsync<RatesResponse>(Relative("/api/rates"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(new RatesInfo(TripCurrencyApiFactory.Rates.AsOf, daysAfterAsOf, expectedStale), response.Rates);
    }

    [Fact]
    public async Task ConvertDeductsTheBankFeeBeforeApplyingTheRate()
    {
        ConversionResponse? response = await _client.GetFromJsonAsync<ConversionResponse>(
            Relative("/api/convert?from=EUR&to=CHF&amount=100&feePercent=1.5&feeFixed=2"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(("EUR", "CHF", 100m, 3.50m, 0.8m), (response.From, response.To, response.Amount, response.Fee, response.Rate));
        Assert.Equal(77.20m, response.Result);
        Assert.False(response.Rates.IsStale);
    }

    [Fact]
    public async Task ConvertWithoutFeeCrossesViaEuroAndRoundsToTargetDecimalPlaces()
    {
        ConversionResponse? response = await _client.GetFromJsonAsync<ConversionResponse>(Relative("/api/convert?from=usd&to=JPY&amount=1.01"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(0m, response.Fee);
        // 1.01 USD * (160 / 1.2) = 134.666... JPY
        Assert.Equal(135m, response.Result);
    }

    [Fact]
    public async Task ConvertCapsTheFeeAtTheAmount()
    {
        ConversionResponse? response = await _client.GetFromJsonAsync<ConversionResponse>(
            Relative("/api/convert?from=EUR&to=USD&amount=5&feeFixed=7.50"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal((5m, 0m), (response.Fee, response.Result));
    }

    [Fact]
    public async Task ConvertReportsStaleRates()
    {
        _factory.Time.SetUtcNow(TripCurrencyApiFactory.At(daysAfterAsOf: 20));

        ConversionResponse? response = await _client.GetFromJsonAsync<ConversionResponse>(Relative("/api/convert?from=EUR&to=USD&amount=1"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(new RatesInfo(TripCurrencyApiFactory.Rates.AsOf, 20, true), response.Rates);
    }

    [Theory]
    [InlineData("/api/convert?from=XXX&to=CHF&amount=1", "from")]
    [InlineData("/api/convert?from=EURO&to=CHF&amount=1", "from")]
    [InlineData("/api/convert?from=EUR&to=C1F&amount=1", "to")]
    [InlineData("/api/convert?from=EUR&to=XXX&amount=1", "to")]
    [InlineData("/api/convert?from=EUR&to=CHF&amount=-1", "amount")]
    [InlineData("/api/convert?from=EUR&to=CHF&amount=1000000000.01", "amount")]
    [InlineData("/api/convert?from=JPY&to=CHF&amount=10.5", "amount")]
    [InlineData("/api/convert?from=EUR&to=CHF&amount=1&feePercent=100.1", "feePercent")]
    [InlineData("/api/convert?from=EUR&to=CHF&amount=1&feeFixed=-0.5", "feeFixed")]
    [InlineData("/api/convert?from=EUR&to=CHF&amount=1&feeFixed=0.001", "feeFixed")]
    [InlineData("/api/quick/XXX", "currency")]
    [InlineData("/api/quick/EU", "currency")]
    [InlineData("/api/quick/CHF?feePercent=101", "feePercent")]
    [InlineData("/api/quick/CHF?feeFixed=0.005", "feeFixed")]
    [InlineData("/api/tip?amount=10&percent=10&currency=XXX", "currency")]
    [InlineData("/api/tip?amount=-10&percent=10&currency=EUR", "amount")]
    [InlineData("/api/tip?amount=79000000000000000000000000000&percent=100&currency=EUR", "amount")]
    [InlineData("/api/tip?amount=47.8&percent=10&currency=JPY", "amount")]
    [InlineData("/api/tip?amount=10&percent=-5&currency=EUR", "percent")]
    public async Task InvalidInputReturnsValidationProblem(string url, string invalidParameter)
    {
        using HttpResponseMessage response = await _client.GetAsync(Relative(url), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        HttpValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal([invalidParameter], problem.Errors.Keys);
    }

    [Theory]
    [InlineData("/api/convert?from=EUR&to=CHF")]
    [InlineData("/api/convert?from=EUR&to=CHF&amount=abc")]
    public async Task UnbindableInputReturnsProblemDetailsInProduction(string url)
    {
        using HttpClient client = _factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production")).CreateClient();

        using HttpResponseMessage response = await client.GetAsync(Relative(url), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task QuickConvertsTypicalCashAmountsFromEuroIntoTheTripCurrency()
    {
        QuickConversionsResponse? response = await _client.GetFromJsonAsync<QuickConversionsResponse>(Relative("/api/quick/jpy"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(("EUR", "JPY"), (response.Home, response.Trip));
        Assert.Equal([5m, 10m, 20m, 50m, 100m, 200m], response.Conversions.Select(c => c.Amount));
        Assert.Equal([800m, 1600m, 3200m, 8000m, 16000m, 32000m], response.Conversions.Select(c => c.Result));
        Assert.False(response.Rates.IsStale);
    }

    [Fact]
    public async Task QuickDeductsTheBankFeeInEuroFromEachCashAmount()
    {
        QuickConversionsResponse? response = await _client.GetFromJsonAsync<QuickConversionsResponse>(
            Relative("/api/quick/USD?feePercent=2&feeFixed=1.50"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal([1.60m, 1.70m, 1.90m, 2.50m, 3.50m, 5.50m], response.Conversions.Select(c => c.Fee));
        // (200 - 5.50) EUR * 1.2 = 233.40 USD
        Assert.Equal(233.40m, response.Conversions[^1].Result);
    }

    [Fact]
    public async Task QuickReportsStaleRates()
    {
        _factory.Time.SetUtcNow(TripCurrencyApiFactory.At(daysAfterAsOf: 8));

        QuickConversionsResponse? response = await _client.GetFromJsonAsync<QuickConversionsResponse>(Relative("/api/quick/CHF"), TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.True(response.Rates.IsStale);
    }

    [Fact]
    public async Task TipIsRoundedToWholeUnitsAndAddedToTheBill()
    {
        TipResponse? response = await _client.GetFromJsonAsync<TipResponse>(Relative("/api/tip?amount=47.80&percent=10&currency=EUR"), TestContext.Current.CancellationToken);

        Assert.Equal(new TipResponse("EUR", 47.80m, 10m, 5m, 52.80m), response);
    }

    [Fact]
    public async Task OpenApiDocumentDescribesEveryEndpoint()
    {
        using JsonDocument document = JsonDocument.Parse(await _client.GetStringAsync(Relative("/openapi/v1.json"), TestContext.Current.CancellationToken));

        JsonElement paths = document.RootElement.GetProperty("paths");
        Assert.Equal(
            ["/api/convert", "/api/quick/{currency}", "/api/rates", "/api/tip"],
            paths.EnumerateObject().Select(path => path.Name).Order(StringComparer.Ordinal));
        Assert.True(paths.GetProperty("/api/convert").GetProperty("get").GetProperty("responses").TryGetProperty("400", out _));
    }

    private static Uri Relative(string url)
    {
        return new Uri(url, UriKind.Relative);
    }
}
