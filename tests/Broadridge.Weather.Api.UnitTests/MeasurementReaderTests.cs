using System.Text;
using AwesomeAssertions;

namespace Broadridge.Weather.Api.UnitTests;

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

    [Theory]
    [InlineData('a', 1, TestDisplayName = "Minimum length")]
    [InlineData('a', 100, TestDisplayName = "Maximum length in one-byte letters")]
    [InlineData('é', 50, TestDisplayName = "Maximum length in two-byte letters")]
    public async Task Accepts_station_name_of_1_to_100_bytes(char letter, int count)
    {
        var stationName = new string(letter, count);

        var measurements = await ReadAsync($$"""{"stationName":"{{stationName}}","temperature":12.0}""");

        measurements.Should().ContainSingle();
    }

    [Theory]
    [InlineData('a', 0, TestDisplayName = "Empty name")]
    [InlineData('a', 101, TestDisplayName = "One-byte letters over the limit")]
    [InlineData('é', 51, TestDisplayName = "Two-byte letters over the limit")]
    public async Task Rejects_station_name_outside_1_to_100_bytes(char letter, int count)
    {
        var stationName = new string(letter, count);

        var read = () => ReadAsync($$"""{"stationName":"{{stationName}}","temperature":12.0}""");

        await read.Should().ThrowAsync<InvalidMeasurementException>();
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
    [InlineData("-99.9", TestDisplayName = "Lowest temperature")]
    [InlineData("12.0", TestDisplayName = "Zero as the fractional digit")]
    [InlineData("99.9", TestDisplayName = "Highest temperature")]
    public async Task Accepts_temperature_within_range(string temperature)
    {
        var measurements = await ReadAsync($$"""{"stationName":"Whatever","temperature":{{temperature}}}""");

        measurements.Should().ContainSingle();
    }

    [Theory]
    [InlineData("-100.0", TestDisplayName = "Below the lowest")]
    [InlineData("100.0", TestDisplayName = "Above the highest")]
    public async Task Rejects_temperature_outside_range(string temperature)
    {
        var read = () => ReadAsync($$"""{"stationName":"Whatever","temperature":{{temperature}}}""");

        await read.Should().ThrowAsync<InvalidMeasurementException>();
    }

    [Theory]
    [InlineData("12", TestDisplayName = "No fractional digit")]
    [InlineData("12.00", TestDisplayName = "An extra zero")]
    [InlineData("12.01", TestDisplayName = "Hundredths")]
    [InlineData("1.25e1", TestDisplayName = "12.5 in exponent notation")]
    public async Task Rejects_temperature_in_invalid_notation(string temperature)
    {
        var read = () => ReadAsync($$"""{"stationName":"Whatever","temperature":{{temperature}}}""");

        await read.Should().ThrowAsync<InvalidMeasurementException>();
    }

    [Theory]
    [InlineData("""{"temperature":12.0}""", TestDisplayName = "No station name")]
    [InlineData("""{"stationName":"Whatever"}""", TestDisplayName = "No temperature")]
    [InlineData("""{"stationName":null,"temperature":12.0}""", TestDisplayName = "Station name that is not a string")]
    [InlineData("""{"stationName":"\ud800","temperature":12.0}""", TestDisplayName = "Station name with an unpaired surrogate")]
    [InlineData("""{"stationName":"Whatever","temperature":"12.0"}""", TestDisplayName = "Temperature that is not a number")]
    [InlineData("""["Whatever",12.0]""", TestDisplayName = "Not an object")]
    public async Task Rejects_json_that_is_not_a_measurement(string line)
    {
        var read = () => ReadAsync(line);

        await read.Should().ThrowAsync<InvalidMeasurementException>();
    }

    [Fact]
    public async Task Reports_a_line_that_is_not_valid_UTF8()
    {
        byte[] jsonl =
        [
            .. """
            {"stationName":"Hamburg","temperature":12.0}
            {"stationName":"Ham
            """u8,
            0xFF,
            .. """burg","temperature":12.0}"""u8,
        ];

        var read = () => ReadAsync(jsonl);

        var rejection = await read.Should().ThrowAsync<InvalidMeasurementException>();
        rejection.Which.LineNumber.Should().Be(2);
    }

    [Theory]
    [InlineData("", TestDisplayName = "Blank line")]
    [InlineData("{", TestDisplayName = "Malformed JSON")]
    [InlineData("""{"stationName":"Whatever","temperature":100.0}""", TestDisplayName = "Invalid measurement")]
    public async Task Reports_the_first_invalid_line(string invalidLine)
    {
        var read = () => ReadAsync(
            $$"""
            {"stationName":"Whatever","temperature":12.0}
            {{invalidLine}}
            {{invalidLine}}
            """);

        var rejection = await read.Should().ThrowAsync<InvalidMeasurementException>();
        rejection.Which.LineNumber.Should().Be(2);
    }

    [Fact]
    public async Task Accepts_measurements_up_to_the_limit()
    {
        var measurements = await ReadAsync(
            """
            {"stationName":"Whatever","temperature":12.0}
            {"stationName":"Whatever","temperature":12.0}
            """, maxMeasurements: 2);

        measurements.Should().HaveCount(2);
    }

    [Fact]
    public async Task Rejects_the_first_measurement_over_the_limit()
    {
        var read = () => ReadAsync(
            """
            {"stationName":"Whatever","temperature":12.0}
            {"stationName":"Whatever","temperature":12.0}
            {"stationName":"Whatever","temperature":12.0}
            """, maxMeasurements: 2);

        var rejection = await read.Should().ThrowAsync<TooManyMeasurementsException>();
        rejection.Which.LineNumber.Should().Be(3);
    }

    private static Task<List<Measurement>> ReadAsync(string jsonl, long maxMeasurements = long.MaxValue) =>
        ReadAsync(Encoding.UTF8.GetBytes(jsonl), maxMeasurements);

    private static async Task<List<Measurement>> ReadAsync(byte[] jsonl, long maxMeasurements = long.MaxValue)
    {
        using var stream = new MemoryStream(jsonl);
        return await MeasurementReader
            .ReadAllAsync(stream, maxMeasurements, TestContext.Current.CancellationToken)
            .ToListAsync();
    }
}
