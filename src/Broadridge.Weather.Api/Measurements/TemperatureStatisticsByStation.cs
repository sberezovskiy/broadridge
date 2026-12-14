using System.Collections;

namespace Broadridge.Weather.Api.Measurements;

public sealed class TemperatureStatisticsByStation : IEnumerable<(string StationName, TemperatureStatistics Statistics)>
{
    private readonly Dictionary<string, TemperatureStatistics> statisticsByStation =
        new(StringComparer.InvariantCultureIgnoreCase);

    public void Add(Measurement measurement)
    {
        if (statisticsByStation.TryGetValue(measurement.StationName, out var statistics))
            statistics.Add(measurement.Temperature);
        else
            statisticsByStation.Add(measurement.StationName, new TemperatureStatistics(measurement.Temperature));
    }

    public IEnumerator<(string StationName, TemperatureStatistics Statistics)> GetEnumerator()
    {
        foreach (var (stationName, statistics) in statisticsByStation)
            yield return (stationName, statistics);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
