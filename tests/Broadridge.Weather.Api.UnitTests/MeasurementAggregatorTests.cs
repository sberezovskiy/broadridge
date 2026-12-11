using AwesomeAssertions;

namespace Broadridge.Weather.Api.UnitTests;

public sealed class MeasurementAggregatorTests
{
    private readonly MeasurementAggregator aggregator = new();

    [Fact]
    public void Finds_the_lowest_and_highest_temperatures()
    {
        aggregator.Add(new Measurement("Whatever", 8.9m));
        aggregator.Add(new Measurement("Whatever", 34.2m));
        aggregator.Add(new Measurement("Whatever", -5.0m));
        aggregator.Add(new Measurement("Whatever", 12.0m));

        var summary = aggregator.GetSummaries().Should().ContainSingle().Which;
        summary.Min.Should().Be(-5.0m);
        summary.Max.Should().Be(34.2m);
    }

    [Fact]
    public void Calculates_the_mean_without_rounding_to_tenths()
    {
        aggregator.Add(new Measurement("Whatever", 12.0m));
        aggregator.Add(new Measurement("Whatever", 12.1m));

        var summary = aggregator.GetSummaries().Should().ContainSingle().Which;
        summary.Mean.Should().Be(12.05m);
    }

    [Fact]
    public void Includes_every_identical_measurement_in_the_mean()
    {
        aggregator.Add(new Measurement("Whatever", 10.0m));
        aggregator.Add(new Measurement("Whatever", 10.0m));
        aggregator.Add(new Measurement("Whatever", 40.0m));

        var summary = aggregator.GetSummaries().Should().ContainSingle().Which;
        summary.Mean.Should().Be(20.0m);
    }

    [Fact]
    public void Groups_measurements_by_station_name_ignoring_letter_case()
    {
        aggregator.Add(new Measurement("New York", 12.0m));
        aggregator.Add(new Measurement("NEW YORK", 12.0m));
        aggregator.Add(new Measurement("new york", 12.0m));

        aggregator.GetSummaries().Should().ContainSingle();
    }

    [Theory]
    [InlineData("NEW YORK", "New York", TestDisplayName = "Uppercase name")]
    [InlineData("st. john's", "St. John's", TestDisplayName = "Name with punctuation")]
    public void Formats_station_names_in_title_case(string submittedName, string expectedName)
    {
        aggregator.Add(new Measurement(submittedName, 12.0m));

        var summary = aggregator.GetSummaries().Should().ContainSingle().Which;
        summary.StationName.Should().Be(expectedName);
    }

    [Fact]
    public void Sorts_summaries_by_station_name()
    {
        // Ordinal order would put É last.
        aggregator.Add(new Measurement("Zürich", 12.0m));
        aggregator.Add(new Measurement("Évora", 12.0m));
        aggregator.Add(new Measurement("Faro", 12.0m));

        var names = aggregator.GetSummaries().Select(summary => summary.StationName);
        names.Should().Equal("Évora", "Faro", "Zürich");
    }
}
