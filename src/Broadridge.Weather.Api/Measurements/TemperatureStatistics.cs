namespace Broadridge.Weather.Api.Measurements;

public sealed class TemperatureStatistics(decimal firstTemperature)
{
    private decimal sum = firstTemperature;
    private long count = 1;

    public decimal Min { get; private set; } = firstTemperature;

    public decimal Mean => sum / count;

    public decimal Max { get; private set; } = firstTemperature;

    public void Add(decimal temperature)
    {
        Min = Math.Min(Min, temperature);
        Max = Math.Max(Max, temperature);
        sum += temperature;
        count++;
    }
}
