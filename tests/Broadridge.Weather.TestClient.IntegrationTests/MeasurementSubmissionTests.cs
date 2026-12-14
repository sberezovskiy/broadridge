using System.Net;
using System.Text;
using AwesomeAssertions;
using Broadridge.Weather.TestClient.IntegrationTests.Infrastructure;
using Broadridge.Weather.TestClient.Measurements;
using Broadridge.Weather.TestClient.WeatherApi;

namespace Broadridge.Weather.TestClient.IntegrationTests;

public sealed class MeasurementSubmissionTests : IClassFixture<ApiFactory>
{
    private readonly CancellationToken cancellationToken = TestContext.Current.CancellationToken;
    private readonly RecordingHandler recorder = new();
    private readonly WeatherApiClient client;

    public MeasurementSubmissionTests(ApiFactory factory)
    {
        client = new WeatherApiClient(factory.CreateDefaultClient(recorder), ApiFactory.ApiKey);
    }

    [Fact]
    public async Task Submits_the_requested_number_of_measurements()
    {
        await client.AggregateAsync(MeasurementGenerator.Generate(1000), Stream.Null, cancellationToken);

        recorder.RequestBody.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().HaveCount(1000);
        recorder.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Copies_the_service_response_to_the_output_stream()
    {
        using var output = new MemoryStream();

        await client.AggregateAsync(MeasurementGenerator.Generate(1000), output, cancellationToken);

        Encoding.UTF8.GetString(output.ToArray()).Should().NotBeEmpty().And.Be(recorder.ResponseBody);
    }
}
