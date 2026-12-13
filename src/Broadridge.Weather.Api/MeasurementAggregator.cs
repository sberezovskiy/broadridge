using System.Globalization;

namespace Broadridge.Weather.Api;

public sealed class MeasurementAggregator
{
    private readonly Dictionary<string, RunningSummary> summariesByStation = new(StringComparer.OrdinalIgnoreCase);

    public void Add(Measurement measurement)
    {
        if (summariesByStation.TryGetValue(measurement.StationName, out var summary))
            summary.Add(measurement.Temperature);
        else
            summariesByStation.Add(measurement.StationName, new RunningSummary(measurement.Temperature));
    }

    public IReadOnlyList<StationSummary> GetSummaries() =>
        summariesByStation
            .Select(station => station.Value.ToStationSummary(ToTitleCase(station.Key)))
            .OrderBy(summary => summary.StationName, StringComparer.InvariantCulture)
            .ToList();

    // ToTitleCase leaves words in capitals unchanged, so they are lowercased first.
    private static string ToTitleCase(string stationName) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(stationName.ToLowerInvariant());

    private sealed class RunningSummary(decimal firstTemperature)
    {
        private decimal min = firstTemperature;
        private decimal max = firstTemperature;
        private decimal sum = firstTemperature;
        private long count = 1;

        public void Add(decimal temperature)
        {
            min = Math.Min(min, temperature);
            max = Math.Max(max, temperature);
            sum += temperature;
            count++;
        }

        public StationSummary ToStationSummary(string stationName) => new(stationName, min, sum / count, max);
    }
}
