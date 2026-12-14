using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class TemperatureStatisticsByStationTests
{
    private readonly TemperatureStatisticsByStation statistics = new();

    [Theory]
    [InlineData("New York", "NEW YORK", TestDisplayName = "Uppercase name")]
    [InlineData("Ρόδος", "ΡΌΔΟΣ", TestDisplayName = "Greek final sigma")]
    [InlineData("Groß", "GROẞ", TestDisplayName = "German sharp S")]
    public void Groups_station_names_case_insensitively(string name, string uppercaseName)
    {
        statistics.Add(new Measurement(name, 10.0m));
        statistics.Add(new Measurement(uppercaseName, 20.0m));

        var station = statistics.Should().ContainSingle().Which;
        station.StationName.Should().Be(name);
        station.Statistics.Mean.Should().Be(15.0m);
    }

    [Fact]
    public void Keeps_temperatures_of_different_stations_separate()
    {
        statistics.Add(new Measurement("Hamburg", 10.0m));
        statistics.Add(new Measurement("Faro", 30.0m));
        statistics.Add(new Measurement("Hamburg", 20.0m));

        var means = statistics.ToDictionary(station => station.StationName, station => station.Statistics.Mean);
        means["Hamburg"].Should().Be(15.0m);
        means["Faro"].Should().Be(30.0m);
    }
}
