using System.Net.Http.Headers;
using Broadridge.Weather.TestClient.Measurements;

namespace Broadridge.Weather.TestClient.WeatherApi;

public sealed class WeatherApiClient(HttpClient httpClient, string apiKey)
{
    /// <summary>Submits the measurements and copies the station summaries the service returns to the output.</summary>
    public async Task AggregateAsync(IEnumerable<Measurement> measurements, Stream output, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "measurements/aggregate")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", apiKey) },
            Content = new JsonLinesContent<Measurement>(measurements),
        };

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await response.Content.CopyToAsync(output, cancellationToken);
    }
}
