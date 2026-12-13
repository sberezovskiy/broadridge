using Broadridge.Weather.Api;

// The specification allows up to this many measurements in one submission.
const long defaultMaxMeasurements = 1_000_000_000;

var builder = WebApplication.CreateBuilder(args);

var apiKey = builder.Configuration["ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
    throw new InvalidOperationException("API startup failed: the ApiKey setting is not configured.");

var maxMeasurements = builder.Configuration.GetValue("MaxMeasurements", defaultMaxMeasurements);
if (maxMeasurements < 1)
    throw new InvalidOperationException("API startup failed: the MaxMeasurements setting must be at least 1.");

var app = builder.Build();
app.MapMeasurementAggregation(apiKey, maxMeasurements);
app.Run();
