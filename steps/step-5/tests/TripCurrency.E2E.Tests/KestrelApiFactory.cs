using Microsoft.AspNetCore.Mvc.Testing;

namespace TripCurrency.E2E.Tests;

/// <summary>Boots the real API, which also hosts the Blazor client, on Kestrel at a free loopback port, so a browser can reach it.</summary>
public sealed class KestrelApiFactory : WebApplicationFactory<Program>
{
    public KestrelApiFactory()
    {
        UseKestrel(0);
        StartServer();
    }

    /// <summary>The address Kestrel listens on, known once the server has started.</summary>
    public Uri ServerAddress => ClientOptions.BaseAddress;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: tests must not need appsettings.Development.json, which holds a secret agents may not read.
        // Static web assets (the Blazor client) are only wired up automatically in Development.
        _ = builder.UseEnvironment("Testing").UseStaticWebAssets();
    }
}
