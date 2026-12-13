using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;

namespace Broadridge.Weather.Api.IntegrationTests;

public sealed class WeatherApiDriver(HttpClient client, string? apiKey)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        PropertyNameCaseInsensitive = false,
        RespectRequiredConstructorParameters = true,
    };

    public Task<IReadOnlyList<StationSummary>> AggregateAsync(string measurements, CancellationToken cancellationToken) =>
        AggregateAsync(new StringContent(measurements, Encoding.UTF8), cancellationToken);

    public async Task<IReadOnlyList<StationSummary>> AggregateAsync(HttpContent measurements, CancellationToken cancellationToken)
    {
        measurements.Headers.ContentType ??= new MediaTypeHeaderValue("text/plain", "utf-8");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/measurements/aggregate") { Content = measurements };
        if (apiKey is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await CreateExceptionAsync(response, cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType.Should().Be(new MediaTypeHeaderValue("text/plain", "utf-8"));

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseSummaries(body).ToList();
    }

    private static IEnumerable<StationSummary> ParseSummaries(string body)
    {
        using var reader = new StringReader(body);
        while (reader.ReadLine() is { } line)
            yield return JsonSerializer.Deserialize<StationSummary>(line, ResponseJsonOptions)!;
    }

    private static async Task<ApiException> CreateExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var problem = response.Content.Headers.ContentType?.MediaType == "application/problem+json"
            ? await response.Content.ReadFromJsonAsync<Problem>(ResponseJsonOptions, cancellationToken)
            : null;

        return new ApiException(response.StatusCode, problem);
    }
}

public sealed record StationSummary(string StationName, decimal Min, decimal Mean, decimal Max);

public sealed record Problem(string? Detail = null, long? LineNumber = null);

public sealed class ApiException(HttpStatusCode statusCode, Problem? problem)
    : Exception($"{(int)statusCode} {statusCode} {problem}")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public Problem? Problem { get; } = problem;
}
