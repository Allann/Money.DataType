using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Hs.Showcase.Api;

/// <summary>The API's own traces, metrics and structured logs, on top of ASP.NET Core's request telemetry.</summary>
internal static partial class Telemetry
{
    /// <summary>The API's spans. ServiceDefaults subscribes to sources named after the application, which this is.</summary>
    public static readonly ActivitySource Source = new(typeof(Telemetry).Assembly.GetName().Name!);

    /// <summary>The API's metrics. ServiceDefaults subscribes to meters named after the application, which this is.</summary>
    public static readonly Meter Meter = new(typeof(Telemetry).Assembly.GetName().Name!);

    /// <summary>How long formatting a currency amount in figures and words takes, tagged by currency and culture.</summary>
    /// <remarks>Formatting takes microseconds, so the default buckets (which start at 5) would put every call in the first one.</remarks>
    public static readonly Histogram<double> AmountFormatDuration = Meter.CreateHistogram(
        "showcase.amount.format.duration",
        unit: "s",
        description: "Duration of formatting a currency amount in figures and words.",
        tags: null,
        advice: new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = [0.00001, 0.000025, 0.00005, 0.0001, 0.00025, 0.0005, 0.001, 0.0025, 0.005, 0.01, 0.025, 0.05, 0.1]
        });

    /// <summary>The log category for the showcase endpoints.</summary>
    public const string Category = "Hs.Showcase.Api.Endpoints";

    [LoggerMessage(EventId = 1000, Level = LogLevel.Warning,
        Message = "{Operation} rejected invalid {InvalidParameters}: {Reasons}")]
    public static partial void RequestRejected(this ILogger logger, string operation, string invalidParameters, string reasons);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Debug, Message = "Listed {Count} {Catalogue}")]
    public static partial void CatalogueListed(this ILogger logger, int count, string catalogue);

    [LoggerMessage(EventId = 1100, Level = LogLevel.Information,
        Message = "Wrote {Number} in {Culture} as \"{Words}\"")]
    public static partial void NumberWritten(this ILogger logger, decimal number, string culture, string words);

    [LoggerMessage(EventId = 1200, Level = LogLevel.Information,
        Message = "Wrote {RequestedValue} {Currency} (rounded to {Value}) in {Culture} as {Figures} / \"{Words}\"")]
    public static partial void AmountWritten(
        this ILogger logger, decimal requestedValue, string currency, decimal value, string culture, string figures, string words);

    [LoggerMessage(EventId = 1300, Level = LogLevel.Information,
        Message = "Divided {Value} {Currency} into {ShareCount} shares: {Shares}")]
    public static partial void AmountDivided(this ILogger logger, decimal value, string currency, int shareCount, IReadOnlyList<string> shares);

    /// <summary>Logs the reasons a request was rejected, and tags the request's span with the parameters at fault.</summary>
    /// <remarks>A 400 is the caller's error, so by OpenTelemetry's HTTP conventions the server span keeps an unset status.</remarks>
    public static void Rejected(this ILogger logger, string operation, Dictionary<string, string[]> errors)
    {
        var parameters = string.Join(", ", errors.Keys);
        var reasons = string.Join(" ", errors.Values.SelectMany(reason => reason));

        logger.RequestRejected(operation, parameters, reasons);
        Activity.Current?.SetTag("showcase.invalid_parameters", parameters);
    }
}
