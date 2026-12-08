using System.Globalization;

using TripCurrency.Contracts;

namespace TripCurrency.Client.Services;

/// <summary>Typed access to the TripCurrency API, which hosts this client on the same origin.</summary>
public sealed class TripCurrencyApi(HttpClient http)
{
    public Task<ApiResult<RatesResponse>> GetRatesAsync(CancellationToken cancellationToken)
    {
        return GetAsync<RatesResponse>("api/rates", cancellationToken);
    }

    public Task<ApiResult<ConversionResponse>> ConvertAsync(
        string from, string to, decimal amount, FeeSettings fee, CancellationToken cancellationToken)
    {
        return GetAsync<ConversionResponse>(
            string.Create(
                CultureInfo.InvariantCulture,
                $"api/convert?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}&amount={amount}&feePercent={fee.Percent}&feeFixed={fee.Fixed}"),
            cancellationToken);
    }

    public Task<ApiResult<QuickConversionsResponse>> GetQuickConversionsAsync(
        string trip, FeeSettings fee, CancellationToken cancellationToken)
    {
        return GetAsync<QuickConversionsResponse>(
            string.Create(
                CultureInfo.InvariantCulture,
                $"api/quick/{Uri.EscapeDataString(trip)}?feePercent={fee.Percent}&feeFixed={fee.Fixed}"),
            cancellationToken);
    }

    private async Task<ApiResult<T>> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using HttpResponseMessage response = await http.GetAsync(new Uri(relativeUrl, UriKind.Relative), cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                T? value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null ? Failure<T>("The API returned an empty response.") : new ApiResult<T>(value, []);
            }

            ProblemResponse? problem = response.Content.Headers.ContentType?.MediaType == "application/problem+json"
                ? await response.Content.ReadFromJsonAsync<ProblemResponse>(cancellationToken)
                : null;

            return problem?.Errors is { Count: > 0 } errors
                ? new ApiResult<T>(null, [.. errors.Values.SelectMany(static messages => messages)])
                : Failure<T>(problem?.Title ?? $"The API answered {(int)response.StatusCode} {response.ReasonPhrase}.");
        }
        catch (HttpRequestException exception)
        {
            return Failure<T>($"The API is not reachable: {exception.Message}");
        }
    }

    private static ApiResult<T> Failure<T>(string message)
        where T : class
    {
        return new ApiResult<T>(null, [message]);
    }
}
