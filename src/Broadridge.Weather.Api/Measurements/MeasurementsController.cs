using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Broadridge.Weather.Api.Measurements;

[ApiController]
[Authorize]
[Route("measurements")]
public sealed class MeasurementsController(MeasurementReader reader) : ControllerBase
{
    [HttpPost("aggregate")]
    [Consumes("application/jsonl")]
    [Produces("application/jsonl")]
    [DisableRequestSizeLimit]
    public async Task<ActionResult<IReadOnlyList<StationSummary>>> Aggregate(CancellationToken cancellationToken)
    {
        var aggregator = new MeasurementAggregator();
        try
        {
            await foreach (var measurement in reader.ReadAllAsync(Request.Body, cancellationToken))
                aggregator.Add(measurement);
        }
        catch (InvalidDataException exception)
        {
            return Problem(detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(aggregator.GetSummaries());
    }
}
