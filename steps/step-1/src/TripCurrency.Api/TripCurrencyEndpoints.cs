using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

using Microsoft.AspNetCore.Http.HttpResults;

using TripCurrency.Api.Logic;

namespace TripCurrency.Api;

public static class TripCurrencyEndpoints
{
    /// <summary>Upper bound for amounts, keeping decimal arithmetic far from overflow.</summary>
    public const string MaxAmount = "1000000000";

    public static IEndpointRouteBuilder MapTripCurrencyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints.MapGroup("/api").WithTags("TripCurrency");

        _ = group.MapGet("/rates", GetRates)
            .WithName("GetRates")
            .WithSummary("Exchange rates per 1 EUR and whether they are stale.");

        _ = group.MapGet("/convert", Convert)
            .WithName("Convert")
            .WithSummary("Converts an amount; the bank fee (percent plus fixed, in the source currency) is deducted first.");

        _ = group.MapGet("/quick/{currency}", GetQuickConversions)
            .WithName("GetQuickConversions")
            .WithSummary("Converts typical cash amounts from EUR into the trip currency; the bank fee (percent plus fixed, in EUR) is deducted first.");

        _ = group.MapGet("/tip", GetTip)
            .WithName("GetTip")
            .WithSummary("Tip as a percentage of a bill, rounded to whole units.");

        // Unknown API paths stay 404 instead of reaching the client's index.html fallback.
        _ = group.MapFallback(static () => TypedResults.NotFound()).ExcludeFromDescription();

        return endpoints;
    }

    internal static Ok<RatesResponse> GetRates(CurrencyConverter converter)
    {
        RateEntry[] entries = [.. converter.Currencies.Select(currency =>
            new RateEntry(currency.Code.Value, currency.DecimalPlaces, converter.GetRate(CurrencyConverter.BaseCurrency, currency)))];

        return TypedResults.Ok(new RatesResponse(CurrencyConverter.BaseCurrency.Code.Value, Info(converter), entries));
    }

    internal static Results<Ok<ConversionResponse>, ValidationProblem> Convert(
        string from,
        string to,
        [Range(typeof(decimal), "0", MaxAmount, ParseLimitsInInvariantCulture = true)] decimal amount,
        CurrencyConverter converter,
        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true)] decimal feePercent = 0m,
        [Range(typeof(decimal), "0", MaxAmount, ParseLimitsInInvariantCulture = true)] decimal feeFixed = 0m)
    {
        Dictionary<string, string[]> errors = [];
        CurrencyCode? source = ParseCode(from, nameof(from), errors);
        CurrencyCode? target = ParseCode(to, nameof(to), errors);
        if (source is not { } sourceCode || target is not { } targetCode)
        {
            return TypedResults.ValidationProblem(errors);
        }

        if (converter.TryGetCurrency(sourceCode, out Currency? sourceCurrency))
        {
            RequireCurrencyPrecision(sourceCurrency, amount, nameof(amount), errors);
            RequireCurrencyPrecision(sourceCurrency, feeFixed, nameof(feeFixed), errors);
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        ConversionResult result = converter.WithFee(new BankFee(feePercent, feeFixed)).Convert(amount, sourceCode, targetCode);
        return result switch
        {
            Converted converted => TypedResults.Ok(ToResponse(converted.Conversion, Info(converter))),
            StaleRates stale => TypedResults.Ok(ToResponse(stale.Conversion, Info(converter) with { IsStale = true, AgeInDays = stale.AgeInDays })),
            UnknownCurrency unknown => TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [unknown.Code == sourceCode ? nameof(from) : nameof(to)] = [UnknownMessage(converter, unknown.Code)],
            }),
            null => throw new UnreachableException("ConversionResult was default-initialized."),
        };
    }

    internal static Results<Ok<QuickConversionsResponse>, ValidationProblem> GetQuickConversions(
        string currency,
        CurrencyConverter converter,
        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true)] decimal feePercent = 0m,
        [Range(typeof(decimal), "0", MaxAmount, ParseLimitsInInvariantCulture = true)] decimal feeFixed = 0m)
    {
        Dictionary<string, string[]> errors = [];
        Currency home = CurrencyConverter.BaseCurrency;
        Currency? trip = Lookup(converter, currency, nameof(currency), errors);
        RequireCurrencyPrecision(home, feeFixed, nameof(feeFixed), errors);

        if (trip is null || errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        RatesInfo info = Info(converter);
        ConversionResponse[] conversions = [.. QuickConversions.For(converter.WithFee(new BankFee(feePercent, feeFixed)), home, trip)
            .Select(conversion => ToResponse(conversion, info))];

        return TypedResults.Ok(new QuickConversionsResponse(home.Code.Value, trip.Code.Value, conversions, info));
    }

    internal static Results<Ok<TipResponse>, ValidationProblem> GetTip(
        [Range(typeof(decimal), "0", MaxAmount, ParseLimitsInInvariantCulture = true)] decimal amount,
        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true)] decimal percent,
        string currency,
        CurrencyConverter converter)
    {
        Dictionary<string, string[]> errors = [];
        Currency? billCurrency = Lookup(converter, currency, nameof(currency), errors);
        RequireCurrencyPrecision(billCurrency, amount, nameof(amount), errors);

        if (billCurrency is null || errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        decimal tip = TipCalculator.Tip(amount, percent);
        return TypedResults.Ok(new TipResponse(billCurrency.Code.Value, amount, percent, tip, amount + tip));
    }

    private static RatesInfo Info(CurrencyConverter converter)
    {
        return new RatesInfo(converter.RatesAsOf, converter.RatesAgeInDays, converter.RatesAreStale);
    }

    private static ConversionResponse ToResponse(Conversion conversion, RatesInfo info)
    {
        return new ConversionResponse(
            conversion.From.Code.Value, conversion.To.Code.Value, conversion.Amount, conversion.Fee, conversion.Rate, conversion.Result, info,
            conversion.Result.ToString("N" + conversion.To.DecimalPlaces) + " " + conversion.To.Code.Value);
    }

    private static CurrencyCode? ParseCode(string text, string parameter, Dictionary<string, string[]> errors)
    {
        if (CurrencyCode.TryParse(text, out CurrencyCode code))
        {
            return code;
        }

        errors[parameter] = [$"'{text}' is not a three-letter ISO 4217 currency code."];
        return null;
    }

    private static Currency? Lookup(CurrencyConverter converter, string text, string parameter, Dictionary<string, string[]> errors)
    {
        if (ParseCode(text, parameter, errors) is not { } code)
        {
            return null;
        }

        if (converter.TryGetCurrency(code, out Currency? currency))
        {
            return currency;
        }

        errors[parameter] = [UnknownMessage(converter, code)];
        return null;
    }

    private static string UnknownMessage(CurrencyConverter converter, CurrencyCode code)
    {
        return $"Unknown currency '{code}'. Known: {string.Join(", ", converter.Currencies)}.";
    }

    private static void RequireCurrencyPrecision(Currency? currency, decimal value, string parameter, Dictionary<string, string[]> errors)
    {
        if (currency is not null && currency.Round(value) != value)
        {
            errors[parameter] = [$"{currency.Code} amounts have at most {currency.DecimalPlaces} decimal places."];
        }
    }
}
