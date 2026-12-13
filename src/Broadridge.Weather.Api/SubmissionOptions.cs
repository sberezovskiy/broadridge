using System.ComponentModel.DataAnnotations;

namespace Broadridge.Weather.Api;

public sealed class SubmissionOptions
{
    /// <summary>The most measurements one submission may contain.</summary>
    [Range(1, long.MaxValue, ErrorMessage = "The MaxMeasurements setting must be at least 1.")]
    public long MaxMeasurements { get; set; }
}
