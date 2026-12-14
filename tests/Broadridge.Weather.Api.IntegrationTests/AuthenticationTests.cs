using System.IO.Pipelines;
using System.Net;
using AwesomeAssertions;
using Broadridge.Weather.Api.IntegrationTests.Driver;
using Broadridge.Weather.Api.IntegrationTests.Infrastructure;
using Microsoft.Extensions.Options;

namespace Broadridge.Weather.Api.IntegrationTests;

public sealed class AuthenticationTests : IAsyncDisposable
{
    private readonly ApiFactory apiFactory = new();

    public ValueTask DisposeAsync() => apiFactory.DisposeAsync();

    [Theory]
    [InlineData("", TestDisplayName = "An empty API key")]
    [InlineData(" ", TestDisplayName = "An API key of spaces only")]
    public void Refuses_to_start_without_an_API_key(string apiKey)
    {
        using var factory = apiFactory.WithWebHostBuilder(builder => builder.UseSetting("ApiKey", apiKey));

        var start = () => factory.CreateClient();

        start.Should().Throw<OptionsValidationException>().WithMessage("*ApiKey*");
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
}
