using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class StationSummaryTests
{
    [Theory]
    [InlineData("NEW YORK", "New York", TestDisplayName = "Uppercase name")]
    [InlineData("st. john's", "St. John's", TestDisplayName = "Name with punctuation")]
    public void Writes_the_station_name_in_title_case(string submittedName, string expectedName)
    {
        var summary = new StationSummary(submittedName, new TemperatureStatistics(12.0m));

        summary.StationName.Should().Be(expectedName);
    }

    [Fact]
    public void Captures_the_statistics_at_the_time_of_creation()
    {
        var statistics = new TemperatureStatistics(10.0m);
        statistics.Add(20.0m);

        var summary = new StationSummary("Hamburg", statistics);
        statistics.Add(5.0m);
        statistics.Add(30.0m);

        summary.Min.Should().Be(10.0m);
        summary.Mean.Should().Be(15.0m);
        summary.Max.Should().Be(20.0m);
    }
}
