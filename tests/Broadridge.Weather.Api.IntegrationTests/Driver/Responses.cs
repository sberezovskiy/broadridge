namespace Broadridge.Weather.Api.IntegrationTests.Driver;

public sealed record StationSummary(string StationName, decimal Min, decimal Mean, decimal Max);

public sealed record Problem(string? Detail = null);
