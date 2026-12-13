using System.IO.Pipelines;
using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.Extensions.Options;

namespace Broadridge.Weather.Api.IntegrationTests;

public sealed class MeasurementAggregationTests : IAsyncDisposable
{
    private readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;
    private readonly ApiFactory apiFactory = new();

    public ValueTask DisposeAsync() => apiFactory.DisposeAsync();

    [Fact]
    public async Task Summarizes_temperatures_by_station()
    {
        var api = new WeatherApiDriver(apiFactory.CreateClient(), ApiFactory.ApiKey);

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
    public async Task Returns_no_summaries_for_an_empty_submission()
    {
        var api = new WeatherApiDriver(apiFactory.CreateClient(), ApiFactory.ApiKey);

        var summaries = await api.AggregateAsync("", cancellationToken);

        summaries.Should().BeEmpty();
    }

    [Fact]
    public async Task Reports_where_and_why_a_submission_is_invalid()
    {
        var api = new WeatherApiDriver(apiFactory.CreateClient(), ApiFactory.ApiKey);

        var aggregate = () => api.AggregateAsync(
            """
            {"stationName":"Hamburg","temperature":12.0}
            {"stationName":"Hamburg","temperature":100.0}
            """, cancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = rejection.Which.Problem;
        problem.Should().NotBeNull();
        problem.LineNumber.Should().Be(2);
        problem.Detail.Should().Contain("temperature");
    }

    [Theory]
    [InlineData("application/x-www-form-urlencoded", TestDisplayName = "Form data")]
    [InlineData("application/json", TestDisplayName = "JSON")]
    public async Task Rejects_a_submission_that_is_not_plain_text(string contentType)
    {
        var api = new WeatherApiDriver(apiFactory.CreateClient(), ApiFactory.ApiKey);
        var measurements = new StringContent(
            """{"stationName":"Hamburg","temperature":12.0}""", Encoding.UTF8, contentType);

        var aggregate = () => api.AggregateAsync(measurements, cancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task Rejects_measurements_over_the_configured_limit()
    {
        using var factory = apiFactory.WithWebHostBuilder(builder => builder.UseSetting("MaxMeasurements", "2"));
        var api = new WeatherApiDriver(factory.CreateClient(), ApiFactory.ApiKey);

        var aggregate = () => api.AggregateAsync(
            """
            {"stationName":"Hamburg","temperature":12.0}
            {"stationName":"Hamburg","temperature":12.0}
            {"stationName":"Hamburg","temperature":12.0}
            """, cancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        var problem = rejection.Which.Problem;
        problem.Should().NotBeNull();
        problem.LineNumber.Should().Be(3);
    }

    [Theory]
    [InlineData("", TestDisplayName = "An empty API key")]
    [InlineData(" ", TestDisplayName = "An API key of spaces only")]
    public void Refuses_to_start_without_an_API_key(string apiKey)
    {
        using var factory = apiFactory.WithWebHostBuilder(builder => builder.UseSetting("ApiKey", apiKey));

        var start = () => factory.CreateClient();

        start.Should().Throw<OptionsValidationException>().WithMessage("*ApiKey*");
    }

    [Theory]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-1", TestDisplayName = "A negative number")]
    public void Refuses_to_start_with_a_measurement_limit_below_one(string maxMeasurements)
    {
        using var factory = apiFactory.WithWebHostBuilder(builder => builder.UseSetting("MaxMeasurements", maxMeasurements));

        var start = () => factory.CreateClient();

        start.Should().Throw<OptionsValidationException>().WithMessage("*MaxMeasurements*");
    }

    [Theory(Timeout = 10_000)]
    [InlineData(null, TestDisplayName = "Without an API key")]
    [InlineData("wrong", TestDisplayName = "With an incorrect API key")]
    public async Task Rejects_an_unauthorized_submission_before_receiving_it(string? apiKey)
    {
        var api = new WeatherApiDriver(apiFactory.CreateClient(), apiKey);
        // Nothing is ever written to the pipe, so this upload never finishes.
        var unfinishedUpload = new StreamContent(new Pipe().Reader.AsStream());

        var aggregate = () => api.AggregateAsync(unfinishedUpload, TestContext.Current.CancellationToken);

        var rejection = await aggregate.Should().ThrowAsync<ApiException>();
        rejection.Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(Timeout = 10_000)]
    public async Task Rejects_an_invalid_measurement_before_the_upload_finishes()
    {
        var api = new WeatherApiDriver(apiFactory.CreateClient(), ApiFactory.ApiKey);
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
