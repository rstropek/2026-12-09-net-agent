using System.Globalization;

using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;

namespace TripCurrency.E2E.Tests;

[Trait("Category", "E2E")]
public sealed class ConverterPageTests(KestrelApiFactory factory) : PageTest, IClassFixture<KestrelApiFactory>
{
    private static readonly CultureInfo BrowserCulture = CultureInfo.GetCultureInfo("en-US");

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions
        {
            BaseURL = factory.ServerAddress.ToString(),
            Locale = BrowserCulture.Name,
        };
    }

    [Fact]
    public async Task ConvertingEurToChfShowsTheAmountTheApiReturns()
    {
        using HttpClient api = factory.CreateClient();
        ConversionResponse expected = await api.GetFromJsonAsync<ConversionResponse>(
            new Uri("/api/convert?from=EUR&to=CHF&amount=100", UriKind.Relative), TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("The API returned no conversion.");

        _ = await Page.GotoAsync("/");
        _ = await Page.GetByLabel("Trip currency").SelectOptionAsync("CHF");
        await Page.GetByLabel("Amount in EUR").FillAsync("100");

        await Expect(Page.GetByTestId("conversion-result").Locator("strong"))
            .ToHaveTextAsync($"{expected.Result.ToString("N2", BrowserCulture)} CHF");
    }

    private sealed record ConversionResponse(string From, string To, decimal Amount, decimal Result);
}
