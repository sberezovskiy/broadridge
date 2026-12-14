using System.IO.Pipelines;
using System.Net;
using System.Text;
using AwesomeAssertions;
using Broadridge.Weather.Api.IntegrationTests.Driver;
using Broadridge.Weather.Api.IntegrationTests.Infrastructure;

namespace Broadridge.Weather.Api.IntegrationTests;

public sealed class MeasurementAggregationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;
    private readonly WeatherApiDriver api = new(factory.CreateClient(), ApiFactory.ApiKey);

    [Fact]
    public async Task Summarizes_temperatures_by_station()
    {
        var summaries = await api.AggregateAsync(
            """
            {"stationName":"ST. JOHN'S","temperature":12.0}
            {"stationName":"st. john's","temperature":12.1}
            {"stationName":"hamburg","temperature":-1.0}
            """, cancellationToken);

        summaries.Should().Equal(
            new StationSummary("Hamburg", Min: -1.0m, Mean: -1.0m, Max: -1.0m),
            new StationSummary("St. John's", Min: 12.0m, Mean: 12.05m, Max: 12.1m));
    }

    [Fact]
    public async Task Sorts_summaries_by_station_name_in_invariant_culture_order()
    {
        var summaries = await api.AggregateAsync(
            """
            {"stationName":"Zürich","temperature":12.0}
            {"stationName":"Évora","temperature":12.0}
            {"stationName":"Faro","temperature":12.0}
            """, cancellationToken);

        summaries.Select(summary => summary.StationName).Should().Equal("Évora", "Faro", "Zürich");
    }

    [Fact]
    public async Task Returns_no_summaries_for_an_empty_submission()
    {
        var summaries = await api.AggregateAsync("", cancellationToken);

        summaries.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{"stationName":"Hamburg","temperature":100.0}""", "temperature", TestDisplayName = "A broken rule")]
    [InlineData("""{"stationName":"Hamburg",""", "end of data", TestDisplayName = "Malformed JSON")]
    public async Task Reports_why_a_submission_is_invalid(string invalidLine, string reason)
    {
        var aggregate = () => api.AggregateAsync(
            $$"""
            {"stationName":"Hamburg","temperature":12.0}
            {{invalidLine}}
            """, cancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = rejection.Which.Problem;
        problem.Should().NotBeNull();
        problem.Detail.Should().Contain(reason);
    }

    [Theory]
    [InlineData("application/x-www-form-urlencoded", TestDisplayName = "Form data")]
    [InlineData("application/json", TestDisplayName = "JSON")]
    [InlineData("text/plain", TestDisplayName = "Plain text")]
    public async Task Rejects_a_submission_that_is_not_JSON_Lines(string contentType)
    {
        var measurements = new StringContent(
            """{"stationName":"Hamburg","temperature":12.0}""", Encoding.UTF8, contentType);

        var aggregate = () => api.AggregateAsync(measurements, cancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
    }

    [Fact(Timeout = 10_000)]
    public async Task Rejects_an_invalid_measurement_before_the_upload_finishes()
    {
        var pipe = new Pipe();
        await pipe.Writer.WriteAsync(
            ("""{"stationName":"Hamburg","temperature":100.0}"""u8 + "\n"u8).ToArray(),
            TestContext.Current.CancellationToken);
        // Nothing more is written to the pipe, so this upload never finishes.
        var unfinishedUpload = new StreamContent(pipe.Reader.AsStream());

        var aggregate = () => api.AggregateAsync(unfinishedUpload, TestContext.Current.CancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
