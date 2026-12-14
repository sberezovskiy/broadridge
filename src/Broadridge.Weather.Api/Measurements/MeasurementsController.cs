using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Broadridge.Weather.Api.Measurements;

[ApiController]
[Authorize]
[Route("measurements")]
public sealed class MeasurementsController : ControllerBase
{
    [HttpPost("aggregate")]
    [Consumes("application/jsonl")]
    [Produces("application/jsonl")]
    [DisableRequestSizeLimit]
    public async Task<ActionResult<IReadOnlyList<StationSummary>>> Aggregate(CancellationToken cancellationToken)
    {
        var statistics = new TemperatureStatisticsByStation();
        try
        {
            await foreach (var measurement in MeasurementReader.ReadAllAsync(Request.Body, cancellationToken))
                statistics.Add(measurement);
        }
        catch (InvalidDataException exception)
        {
            return Problem(detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        var summaries = statistics
            .Select(station => new StationSummary(station.StationName, station.Statistics))
            .OrderBy(summary => summary.StationName, StringComparer.InvariantCulture)
            .ToList();

        return Ok(summaries);
    }
}
