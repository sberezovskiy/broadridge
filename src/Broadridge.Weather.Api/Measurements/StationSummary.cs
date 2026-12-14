using System.Globalization;

namespace Broadridge.Weather.Api.Measurements;

public sealed class StationSummary(string stationName, TemperatureStatistics statistics)
{
    public string StationName { get; } =
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(stationName.ToLowerInvariant());

    public decimal Min { get; } = statistics.Min;

    public decimal Mean { get; } = statistics.Mean;

    public decimal Max { get; } = statistics.Max;
}
