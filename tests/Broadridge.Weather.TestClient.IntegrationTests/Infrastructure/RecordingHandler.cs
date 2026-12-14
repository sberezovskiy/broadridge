using System.Net;

namespace Broadridge.Weather.TestClient.IntegrationTests.Infrastructure;

/// <summary>Records the body of the request the client sends and the response the service returns.</summary>
public sealed class RecordingHandler : DelegatingHandler
{
    public string RequestBody { get; private set; } = "";

    public HttpStatusCode? StatusCode { get; private set; }

    public string ResponseBody { get; private set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
        var response = await base.SendAsync(request, cancellationToken);
        StatusCode = response.StatusCode;
        ResponseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        return response;
    }
}
