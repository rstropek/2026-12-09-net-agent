using System.Net;
using System.Text.RegularExpressions;

namespace TripCurrency.Api.Tests;

public sealed class ClientHostingTests(TripCurrencyApiFactory factory) : IClassFixture<TripCurrencyApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/")]
    [InlineData("/some/client/route")]
    public async Task NonFilePathsOutsideApiServeTheClientIndexPage(string url)
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        string html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("<div id=\"app\">", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task IndexPageReferencesTheFingerprintedFrameworkScriptThatIsServed()
    {
        string html = await _client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        string script = Regex.Match(html, "_framework/blazor\\.webassembly\\.[a-z0-9]+\\.js").Value;
        Assert.NotEmpty(script);
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/" + script, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/unknown")]
    [InlineData("/api/rates/extra/segments")]
    public async Task UnknownApiPathsAreNotFound(string url)
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
