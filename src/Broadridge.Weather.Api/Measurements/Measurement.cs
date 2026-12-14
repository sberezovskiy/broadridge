using System.Globalization;
using System.Text;

namespace Broadridge.Weather.Api.Measurements;

public sealed record Measurement
{
    public Measurement(string stationName, decimal temperature)
    {
        if (Encoding.UTF8.GetByteCount(stationName) is < 1 or > 100)
            throw new ArgumentException("The stationName must occupy 1 to 100 bytes in UTF-8.", nameof(stationName));

        if (temperature.Scale != 1)
            throw new ArgumentException("The temperature must have exactly one fractional digit, as in 12.0.", nameof(temperature));

        if (temperature is < -99.9m or > 99.9m)
            throw new ArgumentOutOfRangeException(nameof(temperature), "The temperature must be from -99.9 to 99.9.");

        StationName = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(stationName.ToLowerInvariant());
        Temperature = temperature;
    }

    public string StationName { get; }

    public decimal Temperature { get; }
}
