using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class MeasurementAggregatorTests
{
    private readonly MeasurementAggregator aggregator = new();

    [Fact]
    public void Summarizes_measurements_of_a_station_named_in_any_letter_case_together()
    {
        aggregator.Add(new Measurement("New York", 10.0m));
        aggregator.Add(new Measurement("NEW YORK", 20.0m));
        aggregator.Add(new Measurement("new york", 30.0m));

        var summary = aggregator.GetSummaries().Should().ContainSingle().Which;
        summary.Mean.Should().Be(20.0m);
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
