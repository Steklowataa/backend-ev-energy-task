using System.ComponentModel.DataAnnotations;

namespace backend.Options;

public sealed class OpenChargeMapOptions
{
    public const string Section = "OpenChargeMap";

    [Required, Url] public string BaseUrl { get; init; } = "";
    [Required] public string ApiKey { get; init; } = "";
    [Range(1, 60)] public int TimeoutSeconds { get; init; } = 15;
    [Range(1, 50)] public double RadiusKm { get; init; } = 3;
    [Range(1, 100)] public int ResultsPerCenter { get; init; } = 4;
    [Range(1, 500)] public int MaxChargers { get; init; } = 25;
    [MinLength(1)] public List<SearchCenter> SearchCenters { get; init; } = new();
}

public sealed record SearchCenter(string Name, double Latitude, double Longitude);