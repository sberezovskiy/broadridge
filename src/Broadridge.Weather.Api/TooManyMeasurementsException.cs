namespace Broadridge.Weather.Api;

public sealed class TooManyMeasurementsException(long lineNumber, long maxMeasurements)
    : Exception($"A submission can contain at most {maxMeasurements} measurements.")
{
    /// <summary>Line number, counted from 1.</summary>
    public long LineNumber { get; } = lineNumber;
}
