using System.Text;
using AwesomeAssertions;
using Broadridge.Weather.Api.Measurements;

namespace Broadridge.Weather.Api.UnitTests.Measurements;

public sealed class MeasurementReaderTests
{
    [Theory]
    [InlineData("\n", TestDisplayName = "With a trailing newline")]
    [InlineData("", TestDisplayName = "Without a trailing newline")]
    public async Task Reads_a_measurement_from_each_line(string trailingNewline)
    {
        var measurements = await ReadAsync(
            """
            {"stationName":"Hamburg","temperature":12.0}
            {"stationName":"Bulawayo","temperature":8.9}
            """ + trailingNewline);

        measurements.Should().Equal(
            new Measurement("Hamburg", 12.0m),
            new Measurement("Bulawayo", 8.9m));
    }

    [Fact]
    public async Task Ignores_a_UTF8_byte_order_mark()
    {
        var measurements = await ReadAsync("\uFEFF" + """{"stationName":"Hamburg","temperature":12.0}""");

        measurements.Should().Equal(new Measurement("Hamburg", 12.0m));
    }

    [Theory]
    [InlineData("utf-16")]
    [InlineData("utf-32")]
    public async Task Rejects_other_encodings_even_with_a_byte_order_mark(string encodingName)
    {
        var encoding = Encoding.GetEncoding(encodingName);
        var line = encoding.GetBytes("""{"stationName":"Hamburg","temperature":12.0}""");

        var read = () => ReadAsync([.. encoding.GetPreamble(), .. line]);

        await read.Should().ThrowAsync<InvalidDataException>();
    }

    [Fact]
    public async Task Counts_station_name_bytes_after_decoding_JSON_escapes()
    {
        // 300 bytes as written, 100 once decoded.
        var escapedName = string.Concat(Enumerable.Repeat(@"\u00e9", 50));

        var measurements = await ReadAsync($$"""{"stationName":"{{escapedName}}","temperature":12.0}""");

        measurements.Should().Equal(new Measurement(new string('é', 50), 12.0m));
    }

    [Theory]
    [InlineData("""{"stationName":"","temperature":12.0}""", "1 to 100 bytes", TestDisplayName = "Empty station name")]
    [InlineData("""{"stationName":"Whatever","temperature":12.00}""", "one fractional digit", TestDisplayName = "Temperature with two fractional digits")]
    [InlineData("""{"stationName":"Whatever","temperature":100.0}""", "from -99.9 to 99.9", TestDisplayName = "Temperature out of range")]
    public async Task Rejects_a_measurement_that_breaks_a_rule_with_its_reason(string line, string reason)
    {
        var read = () => ReadAsync(line);

        await read.Should().ThrowAsync<InvalidDataException>().WithMessage($"*{reason}*");
    }

    [Theory]
    [InlineData("", TestDisplayName = "Blank line")]
    [InlineData("{", TestDisplayName = "Malformed JSON")]
    public async Task Rejects_a_line_that_is_not_JSON(string line)
    {
        var read = () => ReadAsync(
            $$"""
            {"stationName":"Whatever","temperature":12.0}
            {{line}}
            {"stationName":"Whatever","temperature":12.0}
            """);

        await read.Should().ThrowAsync<InvalidDataException>();
    }

    [Theory]
    [InlineData("""{"temperature":12.0}""", TestDisplayName = "No station name")]
    [InlineData("""{"stationName":"Whatever"}""", TestDisplayName = "No temperature")]
    [InlineData("""{"stationName":null,"temperature":12.0}""", TestDisplayName = "Null station name")]
    [InlineData("""{"stationName":"\ud800","temperature":12.0}""", TestDisplayName = "Station name with an unpaired surrogate")]
    [InlineData("""{"stationName":"Whatever","temperature":"12.0"}""", TestDisplayName = "Temperature that is not a number")]
    [InlineData("""["Whatever",12.0]""", TestDisplayName = "Not an object")]
    [InlineData("null", TestDisplayName = "Null")]
    public async Task Rejects_json_that_is_not_a_measurement(string line)
    {
        var read = () => ReadAsync(line);

        await read.Should().ThrowAsync<InvalidDataException>();
    }

    private static Task<List<Measurement>> ReadAsync(string jsonl) => ReadAsync(Encoding.UTF8.GetBytes(jsonl));

    private static async Task<List<Measurement>> ReadAsync(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return await MeasurementReader.ReadAllAsync(stream, TestContext.Current.CancellationToken).ToListAsync();
    }
}
