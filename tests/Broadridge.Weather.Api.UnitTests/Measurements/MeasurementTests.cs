using System.Globalization;
using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class MeasurementTests
{
    [Theory]
    [InlineData('a', 1, TestDisplayName = "Minimum length")]
    [InlineData('a', 100, TestDisplayName = "Maximum length in one-byte letters")]
    [InlineData('é', 50, TestDisplayName = "Maximum length in two-byte letters")]
    public void Accepts_station_name_of_1_to_100_bytes(char letter, int count)
    {
        var create = () => new Measurement(new string(letter, count), 12.0m);

        create.Should().NotThrow();
    }

    [Theory]
    [InlineData('a', 0, TestDisplayName = "Empty name")]
    [InlineData('a', 101, TestDisplayName = "One-byte letters over the limit")]
    [InlineData('é', 51, TestDisplayName = "Two-byte letters over the limit")]
    public void Rejects_station_name_outside_1_to_100_bytes(char letter, int count)
    {
        var create = () => new Measurement(new string(letter, count), 12.0m);

        create.Should().Throw<ArgumentException>().WithParameterName("stationName");
    }

    [Fact]
    public void Preserves_the_submitted_station_name()
    {
        var measurement = new Measurement("NEW YORK", 12.0m);

        measurement.StationName.Should().Be("NEW YORK");
    }

    [Theory]
    [InlineData("-99.9", TestDisplayName = "Lowest temperature")]
    [InlineData("12.0", TestDisplayName = "Zero as the fractional digit")]
    [InlineData("99.9", TestDisplayName = "Highest temperature")]
    public void Accepts_temperature_within_range(string temperature)
    {
        var value = ParseTemperature(temperature);

        var measurement = new Measurement("Whatever", value);

        measurement.Temperature.Should().Be(value);
    }

    [Theory]
    [InlineData("-100.0", TestDisplayName = "Below the lowest")]
    [InlineData("100.0", TestDisplayName = "Above the highest")]
    public void Rejects_temperature_outside_range(string temperature)
    {
        var create = () => new Measurement("Whatever", ParseTemperature(temperature));

        create.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("temperature");
    }

    [Theory]
    [InlineData("12", TestDisplayName = "No fractional digit")]
    [InlineData("12.00", TestDisplayName = "An extra zero")]
    [InlineData("12.01", TestDisplayName = "Hundredths")]
    public void Rejects_temperature_without_exactly_one_fractional_digit(string temperature)
    {
        var create = () => new Measurement("Whatever", ParseTemperature(temperature));

        create.Should().Throw<ArgumentException>().WithParameterName("temperature");
    }

    // A decimal keeps the fractional digits it is written with, which an attribute argument cannot express.
    private static decimal ParseTemperature(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}
