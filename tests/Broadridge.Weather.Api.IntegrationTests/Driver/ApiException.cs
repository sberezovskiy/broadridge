using System.Net;

namespace Broadridge.Weather.Api.IntegrationTests.Driver;

public sealed class ApiException(HttpStatusCode statusCode, Problem? problem)
    : Exception($"{(int)statusCode} {statusCode} {problem}")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public Problem? Problem { get; } = problem;
}
