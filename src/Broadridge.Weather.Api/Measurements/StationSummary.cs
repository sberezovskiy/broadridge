namespace Broadridge.Weather.Api.Measurements;

public sealed class StationSummary(Measurement firstMeasurement)
{
    private decimal sum = firstMeasurement.Temperature;
    private long count = 1;

    public string StationName { get; } = firstMeasurement.StationName;

    public decimal Min { get; private set; } = firstMeasurement.Temperature;

    public decimal Mean => sum / count;

    public decimal Max { get; private set; } = firstMeasurement.Temperature;

    public void Add(Measurement measurement)
    {
        if (measurement.StationName != StationName)
            throw new ArgumentException($"The measurement belongs to {measurement.StationName}, not {StationName}.", nameof(measurement));

        Min = Math.Min(Min, measurement.Temperature);
        Max = Math.Max(Max, measurement.Temperature);
        sum += measurement.Temperature;
        count++;
    }
}
