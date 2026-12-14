namespace Broadridge.Weather.TestClient.Measurements;

public static class MeasurementGenerator
{
    private static readonly string[] StationNames =
        ["Bridgetown", "Bulawayo", "Conakry", "Cracow", "Hamburg", "Istanbul", "Palembang", "Roseau", "St. John's", "Zürich"];

    // Whole tenths times 0.1m keep one fractional digit, as the service requires, even for 12.0.
    public static IEnumerable<Measurement> Generate(int count) =>
        Enumerable.Range(0, count).Select(_ => new Measurement(
            StationNames[Random.Shared.Next(StationNames.Length)],
            Random.Shared.Next(-999, 1000) * 0.1m));
}
