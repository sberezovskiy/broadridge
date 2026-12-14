using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Broadridge.Weather.Api.Measurements;

public static class MeasurementReader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>Reads one measurement from each line of UTF-8 JSONL as the lines arrive.</summary>
    /// <exception cref="InvalidDataException">A line is not a valid measurement. The message gives the reason.</exception>
    public static async IAsyncEnumerable<Measurement> ReadAllAsync(
        Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
            yield return Parse(line);
    }

    private static Measurement Parse(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<Measurement>(line, JsonOptions)
                ?? throw new InvalidDataException("A measurement must be a JSON object, not null.");
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            throw new InvalidDataException(exception.Message, exception);
        }
    }
}
