using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Broadridge.Weather.Api;

public static class MeasurementReader
{
    private const int MaxStationNameBytes = 100;
    private const decimal MinTemperature = -99.9m;
    private const decimal MaxTemperature = 99.9m;
    private const char ReplacementCharacter = '\uFFFD';

    public static async IAsyncEnumerable<Measurement> ReadAllAsync(
        Stream stream,
        long maxMeasurements,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        long lineNumber = 0;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;
            if (lineNumber > maxMeasurements)
                throw new TooManyMeasurementsException(lineNumber, maxMeasurements);

            yield return Parse(line, lineNumber);
        }
    }

    private static Measurement Parse(string line, long lineNumber)
    {
        if (line.Length == 0)
            throw new InvalidMeasurementException(lineNumber, "The line is blank.");

        // StreamReader turns invalid UTF-8 into U+FFFD. A decoder that throws instead fails
        // on a whole buffer, ahead of the line being read, so it cannot give the line number.
        if (line.Contains(ReplacementCharacter))
            throw new InvalidMeasurementException(lineNumber, "The line is not valid UTF-8.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            throw new InvalidMeasurementException(lineNumber, "The line is not valid JSON.");
        }

        using (document)
            return ToMeasurement(document.RootElement, lineNumber);
    }

    private static Measurement ToMeasurement(JsonElement json, long lineNumber)
    {
        if (json.ValueKind != JsonValueKind.Object)
            throw new InvalidMeasurementException(lineNumber, "The line is not a JSON object.");

        if (!json.TryGetProperty("stationName", out var stationNameJson) || stationNameJson.ValueKind != JsonValueKind.String)
            throw new InvalidMeasurementException(lineNumber, "The stationName must be a string.");

        string stationName;
        try
        {
            stationName = stationNameJson.GetString()!;
        }
        catch (InvalidOperationException)
        {
            // An escape such as \ud800 is valid JSON but no valid text.
            throw new InvalidMeasurementException(lineNumber, "The stationName must be valid Unicode text.");
        }

        if (Encoding.UTF8.GetByteCount(stationName) is < 1 or > MaxStationNameBytes)
            throw new InvalidMeasurementException(lineNumber, $"The stationName must occupy 1 to {MaxStationNameBytes} bytes in UTF-8.");

        if (!json.TryGetProperty("temperature", out var temperatureJson) || temperatureJson.ValueKind != JsonValueKind.Number)
            throw new InvalidMeasurementException(lineNumber, "The temperature must be a number.");

        if (!HasOneFractionalDigit(temperatureJson.GetRawText()))
            throw new InvalidMeasurementException(lineNumber, "The temperature must have exactly one fractional digit, as in 12.0.");

        if (!temperatureJson.TryGetDecimal(out var temperature) || temperature is < MinTemperature or > MaxTemperature)
            throw new InvalidMeasurementException(
                lineNumber,
                FormattableString.Invariant($"The temperature must be from {MinTemperature} to {MaxTemperature}."));

        return new Measurement(stationName, temperature);
    }

    // JSON allows an exponent only after the fractional digits, so a point
    // just before the last character rules out both an exponent and more digits.
    private static bool HasOneFractionalDigit(string number) =>
        number.IndexOf('.') == number.Length - 2;
}
