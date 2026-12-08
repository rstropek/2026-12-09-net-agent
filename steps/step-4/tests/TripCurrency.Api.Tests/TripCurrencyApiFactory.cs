using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using TripCurrency.Logic;

namespace TripCurrency.Api.Tests;

/// <summary>Hosts the API in memory with test-owned rates and a <see cref="FakeTimeProvider"/> in place of <see cref="TimeProvider.System"/>.</summary>
public sealed class TripCurrencyApiFactory : WebApplicationFactory<Program>
{
    public static RateTable Rates { get; } = new(new DateOnly(2026, 3, 1), new Dictionary<Currency, decimal>
    {
        [Currency.CHF] = 0.8m,
        [Currency.JPY] = 160m,
        [Currency.USD] = 1.2m,
    });

    /// <summary>Two days after <see cref="Rates"/> were published, so they are fresh.</summary>
    public static DateTimeOffset FreshNow { get; } = At(daysAfterAsOf: 2);

    public FakeTimeProvider Time { get; } = new(FreshNow);

    public static DateTimeOffset At(int daysAfterAsOf, TimeOnly timeOfDay = default)
    {
        return new DateTimeOffset(Rates.AsOf.AddDays(daysAfterAsOf), timeOfDay, TimeSpan.Zero);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: tests must not need appsettings.Development.json, which holds a secret agents may not read.
        // Static web assets (the Blazor client) are only wired up automatically in Development.
        _ = builder.UseEnvironment("Testing").UseStaticWebAssets();
        _ = builder.ConfigureTestServices(services =>
        {
            _ = services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time));
            _ = services.Replace(ServiceDescriptor.Singleton(_ => new CurrencyConverter(Rates, Time)));
        });
    }
}
