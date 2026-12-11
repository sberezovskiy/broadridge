namespace Broadridge.Weather.Api;

public sealed class InvalidMeasurementException(long lineNumber, string reason) : Exception(reason)
{
    /// <summary>Line number, counted from 1.</summary>
    public long LineNumber { get; } = lineNumber;
}
