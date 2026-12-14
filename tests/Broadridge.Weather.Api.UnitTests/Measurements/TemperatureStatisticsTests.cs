using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class TemperatureStatisticsTests
{
    [Fact]
    public void Summarizes_a_single_temperature()
    {
        var statistics = new TemperatureStatistics(8.9m);

        statistics.Min.Should().Be(8.9m);
        statistics.Mean.Should().Be(8.9m);
        statistics.Max.Should().Be(8.9m);
    }

    [Fact]
    public void Finds_the_lowest_and_highest_temperatures()
    {
        var statistics = new TemperatureStatistics(8.9m);
        statistics.Add(34.2m);
        statistics.Add(-5.0m);
        statistics.Add(12.0m);

        statistics.Min.Should().Be(-5.0m);
        statistics.Max.Should().Be(34.2m);
    }

    [Fact]
    public void Calculates_the_mean_without_rounding_to_tenths()
    {
        var statistics = new TemperatureStatistics(12.0m);
        statistics.Add(12.1m);

        statistics.Mean.Should().Be(12.05m);
    }

    [Fact]
    public void Includes_every_identical_measurement_in_the_mean()
    {
        var statistics = new TemperatureStatistics(10.0m);
        statistics.Add(10.0m);
        statistics.Add(40.0m);

        statistics.Mean.Should().Be(20.0m);
    }
}
