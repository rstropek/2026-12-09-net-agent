using System.Globalization;

using Microsoft.AspNetCore.Components;

using TripCurrency.Client.Services;
using TripCurrency.Contracts;

namespace TripCurrency.Client.Pages;

public sealed partial class Home : IDisposable
{
    private RatesResponse? _rates;
    private RatesInfo? _ratesInfo;
    private IReadOnlyList<string> _ratesErrors = [];

    private ConversionResponse? _conversion;
    private IReadOnlyList<string> _conversionErrors = [];
    private CancellationTokenSource? _conversionRequest;

    private QuickConversionsResponse? _quick;
    private IReadOnlyList<string> _quickErrors = [];
    private CancellationTokenSource? _quickRequest;

    private bool _fromHome = true;

    [Inject]
    public required TripCurrencyApi Api { get; set; }

    private string TripCurrency { get; set; } = "";

    private decimal FeePercent { get; set; }

    private decimal FeeFixed { get; set; }

    private decimal? Amount { get; set; } = 100m;

    private string HomeCurrency => _rates?.BaseCurrency ?? "";

    private string From => _fromHome ? HomeCurrency : TripCurrency;

    private string To => _fromHome ? TripCurrency : HomeCurrency;

    private IEnumerable<RateEntry> TripCurrencies => _rates is null
        ? []
        : _rates.Currencies
            .Where(entry => entry.Currency != _rates.BaseCurrency)
            .OrderBy(static entry => entry.Currency, StringComparer.Ordinal);

    public void Dispose()
    {
        _conversionRequest?.Cancel();
        _conversionRequest?.Dispose();
        _quickRequest?.Cancel();
        _quickRequest?.Dispose();
    }

    protected override async Task OnInitializedAsync()
    {
        ApiResult<RatesResponse> result = await Api.GetRatesAsync(CancellationToken.None);
        (_rates, _ratesErrors) = (result.Value, result.Errors);
        if (_rates is null)
        {
            return;
        }

        _ratesInfo = _rates.Rates;
        TripCurrency = TripCurrencies.FirstOrDefault()?.Currency ?? _rates.BaseCurrency;
        await RefreshAllAsync();
    }

    private Task RefreshAllAsync()
    {
        return Task.WhenAll(ConvertAsync(), LoadQuickConversionsAsync());
    }

    private Task SwapAsync()
    {
        _fromHome = !_fromHome;
        return ConvertAsync();
    }

    private async Task ConvertAsync()
    {
        CancellationToken cancellationToken = Restart(ref _conversionRequest);
        if (Amount is not { } amount)
        {
            (_conversion, _conversionErrors) = (null, []);
            return;
        }

        try
        {
            ApiResult<ConversionResponse> result = await Api.ConvertAsync(From, To, amount, Fee(), cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                (_conversion, _conversionErrors) = (result.Value, result.Errors);
                _ratesInfo = result.Value?.Rates ?? _ratesInfo;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A newer input superseded this request.
        }
    }

    private async Task LoadQuickConversionsAsync()
    {
        CancellationToken cancellationToken = Restart(ref _quickRequest);
        try
        {
            ApiResult<QuickConversionsResponse> result = await Api.GetQuickConversionsAsync(TripCurrency, Fee(), cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                (_quick, _quickErrors) = (result.Value, result.Errors);
                _ratesInfo = result.Value?.Rates ?? _ratesInfo;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A newer input superseded this request.
        }
    }

    private FeeSettings Fee()
    {
        return new FeeSettings(FeePercent, FeeFixed);
    }

    private string Format(decimal amount, string currency)
    {
        int decimalPlaces = _rates?.Currencies.FirstOrDefault(entry => entry.Currency == currency)?.DecimalPlaces ?? 2;
        return amount.ToString("N" + decimalPlaces.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture);
    }

    private static CancellationToken Restart(ref CancellationTokenSource? request)
    {
        request?.Cancel();
        request?.Dispose();
        request = new CancellationTokenSource();
        return request.Token;
    }
}
