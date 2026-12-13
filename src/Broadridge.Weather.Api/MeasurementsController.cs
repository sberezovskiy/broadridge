using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Broadridge.Weather.Api;

[ApiController]
[Authorize]
[Route("measurements")]
public sealed class MeasurementsController(IOptions<SubmissionOptions> options) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // The response is plain text, not HTML, so names such as St. John's need no escaping.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [HttpPost("aggregate")]
    // Without it, MVC reads a form body before the action and leaves the stream empty.
    [Consumes("text/plain")]
    [DisableRequestSizeLimit] // The specification limits measurements, not bytes.
    public async Task<IResult> Aggregate(CancellationToken cancellationToken)
    {
        var aggregator = new MeasurementAggregator();
        try
        {
            var measurements = MeasurementReader.ReadAllAsync(Request.Body, options.Value.MaxMeasurements, cancellationToken);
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
