using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace TripCurrency.Api.Tests;

public class ConvertTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ConvertReturnsOk()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
            new Uri("/api/convert?from=EUR&to=CHF&amount=100", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
