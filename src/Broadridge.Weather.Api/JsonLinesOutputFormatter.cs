using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace Broadridge.Weather.Api;

/// <summary>Writes a sequence as JSON Lines, one JSON value per line.</summary>
public sealed class JsonLinesOutputFormatter : OutputFormatter
{
    private readonly JsonSerializerOptions serializerOptions;

    public JsonLinesOutputFormatter(JsonSerializerOptions serializerOptions)
    {
        this.serializerOptions = serializerOptions;
        SupportedMediaTypes.Add("application/jsonl");
    }

    protected override bool CanWriteType(Type? type) => typeof(IEnumerable<object>).IsAssignableFrom(type);

    public override async Task WriteResponseBodyAsync(OutputFormatterWriteContext context)
    {
        var body = context.HttpContext.Response.Body;
        var cancellationToken = context.HttpContext.RequestAborted;

        foreach (var value in (IEnumerable<object>)context.Object!)
        {
            await JsonSerializer.SerializeAsync(body, value, serializerOptions, cancellationToken);
            await body.WriteAsync("\n"u8.ToArray(), cancellationToken);
        }
    }
}
