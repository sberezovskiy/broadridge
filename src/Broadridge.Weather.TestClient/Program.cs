using System.Diagnostics;
using Broadridge.Weather.TestClient.Measurements;
using Broadridge.Weather.TestClient.WeatherApi;
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

if (!int.TryParse(configuration["Count"], out var count) || count < 0)
    throw new InvalidOperationException("Set Count to a non-negative integer.");

var apiKey = configuration["ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
    throw new InvalidOperationException("The ApiKey setting is not configured.");

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(configuration["ServiceUrl"] ?? "http://localhost:5000"),
    // A billion measurements take longer than the default 100-second timeout.
    Timeout = Timeout.InfiniteTimeSpan,
};

var client = new WeatherApiClient(httpClient, apiKey);
var measurements = MeasurementGenerator.Generate(count);
await using var output = Console.OpenStandardOutput();

var timer = Stopwatch.StartNew();
await client.AggregateAsync(measurements, output, CancellationToken.None);
Console.Error.WriteLine($"Request completed in {timer.Elapsed}");
