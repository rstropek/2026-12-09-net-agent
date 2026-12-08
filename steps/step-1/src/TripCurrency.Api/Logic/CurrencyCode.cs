using System.Diagnostics.CodeAnalysis;

namespace TripCurrency.Api.Logic;

/// <summary>
/// A syntactically valid ISO 4217 code: three ASCII letters, stored upper-case.
/// Parse it once at the boundary; whether the rate table knows the code is a separate question.
/// </summary>
public readonly record struct CurrencyCode
{
    private CurrencyCode(string value)
    {
        Value = value;
    }

    /// <summary>The upper-case code; empty for <c>default(CurrencyCode)</c>.</summary>
    public string Value { get => field ?? ""; private init; }

    public static bool TryParse([NotNullWhen(true)] string? text, out CurrencyCode code)
    {
        if (text is { Length: 3 } && text.All(char.IsAsciiLetter))
        {
            code = new CurrencyCode(text.ToUpperInvariant());
            return true;
        }

        code = default;
        return false;
    }

    public static CurrencyCode Parse(string text)
    {
        return TryParse(text, out CurrencyCode code)
            ? code
            : throw new FormatException($"'{text}' is not a three-letter ISO 4217 currency code.");
    }

    public override string ToString()
    {
        return Value;
    }
}
