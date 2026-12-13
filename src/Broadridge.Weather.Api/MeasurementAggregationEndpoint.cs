using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Broadridge.Weather.Api;

public static class MeasurementAggregationEndpoint
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // The response is plain text, not HTML, so names such as St. John's need no escaping.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static IEndpointConventionBuilder MapMeasurementAggregation(
        this IEndpointRouteBuilder endpoints,
        string apiKey,
        long maxMeasurements) =>
        endpoints
            .MapPost(
                "/measurements/aggregate",
                (HttpContext context, CancellationToken cancellationToken) =>
                    AggregateAsync(context, apiKey, maxMeasurements, cancellationToken))
            // The specification limits measurements, not bytes.
            .WithMetadata(new DisableRequestSizeLimitAttribute());

    private static async Task<IResult> AggregateAsync(
        HttpContext context,
        string apiKey,
        long maxMeasurements,
        CancellationToken cancellationToken)
    {
        if (!HasApiKey(context.Request, apiKey))
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            return Results.Unauthorized();
        }

        var aggregator = new MeasurementAggregator();
        try
        {
            var measurements = MeasurementReader.ReadAllAsync(context.Request.Body, maxMeasurements, cancellationToken);
            await foreach (var measurement in measurements)
                aggregator.Add(measurement);
        }
        catch (InvalidMeasurementException exception)
        {
            return LineProblem(StatusCodes.Status400BadRequest, exception.LineNumber, exception.Message);
        }
        catch (TooManyMeasurementsException exception)
        {
            return LineProblem(StatusCodes.Status413PayloadTooLarge, exception.LineNumber, exception.Message);
        }

        var summaries = aggregator.GetSummaries();
        return Results.Stream(
            body => WriteJsonLinesAsync(body, summaries, cancellationToken),
            "text/plain; charset=utf-8");
    }

    // A constant-time comparison does not reveal how much of a guessed key is right.
    private static bool HasApiKey(HttpRequest request, string apiKey) =>
        AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var authorization)
        && authorization.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
        && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(authorization.Parameter ?? ""),
            Encoding.UTF8.GetBytes(apiKey));

    private static IResult LineProblem(int statusCode, long lineNumber, string reason) =>
        Results.Problem(
            detail: reason,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["lineNumber"] = lineNumber });

    private static async Task WriteJsonLinesAsync(
        Stream body,
        IEnumerable<StationSummary> summaries,
        CancellationToken cancellationToken)
    {
        foreach (var summary in summaries)
        {
            await JsonSerializer.SerializeAsync(body, summary, JsonOptions, cancellationToken);
            await body.WriteAsync("\n"u8.ToArray(), cancellationToken);
        }
    }
}
