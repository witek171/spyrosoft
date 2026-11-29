using System.ComponentModel.DataAnnotations;

namespace EvCharging.Infrastructure.CarbonIntensity;

public sealed class CarbonIntensityOptions
{
    public const string SectionName = "CarbonIntensity";

    [Required, Url]
    public string BaseUrl { get; set; } = "https://api.carbonintensity.org.uk/";

    [Range(0, 1440)]
    public int CacheMinutes { get; set; } = 15;

    [Range(0, 168)]
    public int StaleFallbackHours { get; set; } = 12;
}
