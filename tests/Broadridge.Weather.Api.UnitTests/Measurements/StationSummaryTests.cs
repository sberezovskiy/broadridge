using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class StationSummaryTests
{
    [Fact]
    public void Summarizes_a_single_measurement()
    {
        var summary = new StationSummary(new Measurement("Whatever", 8.9m));

        summary.Min.Should().Be(8.9m);
        summary.Mean.Should().Be(8.9m);
        summary.Max.Should().Be(8.9m);
    }

    [Fact]
    public void Finds_the_lowest_and_highest_temperatures()
    {
        var summary = new StationSummary(new Measurement("Whatever", 8.9m));
        summary.Add(new Measurement("Whatever", 34.2m));
        summary.Add(new Measurement("Whatever", -5.0m));
        summary.Add(new Measurement("Whatever", 12.0m));

        summary.Min.Should().Be(-5.0m);
        summary.Max.Should().Be(34.2m);
    }

    [Fact]
    public void Calculates_the_mean_without_rounding_to_tenths()
    {
        var summary = new StationSummary(new Measurement("Whatever", 12.0m));
        summary.Add(new Measurement("Whatever", 12.1m));

        summary.Mean.Should().Be(12.05m);
    }

    [Fact]
    public void Includes_every_identical_measurement_in_the_mean()
    {
        var summary = new StationSummary(new Measurement("Whatever", 10.0m));
        summary.Add(new Measurement("Whatever", 10.0m));
        summary.Add(new Measurement("Whatever", 40.0m));

        summary.Mean.Should().Be(20.0m);
    }

    [Fact]
    public void Rejects_a_measurement_of_another_station()
    {
        var summary = new StationSummary(new Measurement("New York", 12.0m));

        var add = () => summary.Add(new Measurement("Hamburg", 12.0m));

        add.Should().Throw<ArgumentException>().WithParameterName("measurement");
    }
}
