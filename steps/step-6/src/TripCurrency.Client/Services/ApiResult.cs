namespace TripCurrency.Client.Services;

/// <summary>Bank fee per conversion: a percentage (1.5 means 1.5 %) plus a fixed amount in the source currency.</summary>
public sealed record FeeSettings(decimal Percent, decimal Fixed);

/// <summary>The fields of a ProblemDetails or ValidationProblemDetails body the client shows.</summary>
public sealed record ProblemResponse(string? Title, Dictionary<string, string[]>? Errors);

/// <summary>Either the response body or the error messages to show instead.</summary>
public sealed record ApiResult<T>(T? Value, IReadOnlyList<string> Errors)
    where T : class;
