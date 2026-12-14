using System.Text.Encodings.Web;
using Broadridge.Weather.Api;
using Broadridge.Weather.Api.Authentication;
using Broadridge.Weather.Api.Measurements;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
builder.Services.AddOptions<MvcOptions>()
    .Configure<IOptions<JsonOptions>>((mvc, json) => mvc.OutputFormatters.Add(new JsonLinesOutputFormatter(json.Value.JsonSerializerOptions)));
builder.Services.AddSingleton<MeasurementReader>();
builder.Services
    .AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, configureOptions: null);
builder.Services.AddOptions<ApiKeyAuthenticationOptions>(ApiKeyAuthenticationHandler.SchemeName)
    .Bind(builder.Configuration)
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
