namespace Broadridge.Weather.Api.Measurements;

public sealed class MeasurementAggregator
{
    private readonly Dictionary<string, StationSummary> summaries = new();

    public void Add(Measurement measurement)
    {
        if (summaries.TryGetValue(measurement.StationName, out var stationSummary))
            stationSummary.Add(measurement);
        else
            summaries.Add(measurement.StationName, new StationSummary(measurement));
    }

    public IReadOnlyList<StationSummary> GetSummaries() =>
        summaries.Values.OrderBy(summary => summary.StationName, StringComparer.InvariantCulture).ToList();
}
