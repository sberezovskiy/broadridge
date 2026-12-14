using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Broadridge.Weather.TestClient;

/// <summary>Writes a sequence as JSON Lines into the request stream while the request is sent.</summary>
public sealed class JsonLinesContent<T> : HttpContent
{
    private readonly IEnumerable<T> values;

    public JsonLinesContent(IEnumerable<T> values)
    {
        this.values = values;
        Headers.ContentType = new MediaTypeHeaderValue("application/jsonl");
    }

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        await using var writer = new StreamWriter(stream, leaveOpen: true) { NewLine = "\n" };
        foreach (var value in values)
            await writer.WriteLineAsync(JsonSerializer.Serialize(value, JsonSerializerOptions.Web));
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
