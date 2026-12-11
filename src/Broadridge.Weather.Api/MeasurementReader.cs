namespace Broadridge.Weather.Api;

public static class MeasurementReader
{
    public static IAsyncEnumerable<Measurement> ReadAllAsync(
        Stream stream,
        long maxMeasurements,
        CancellationToken cancellationToken) => throw new NotImplementedException();
}
