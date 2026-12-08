using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace TripCurrency.Api.Tests;

public class ConvertTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ConvertReturnsOk()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/convert?from=EUR&to=CHF&amount=100", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
