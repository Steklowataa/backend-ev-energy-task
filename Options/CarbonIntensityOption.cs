using System.ComponentModel.DataAnnotations;

namespace backend.Options;

public sealed class CarbonIntensityOptions
{
    public const string Section = "CarbonIntensityApi";

    [Required, Url] public string BaseUrl { get; init; } = "";
    [Range(1, 60)] public int TimeoutSeconds { get; init; } = 10;
    [Range(1, 120)] public int CacheMinutes { get; init; } = 10;
}