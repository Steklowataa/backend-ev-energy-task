using backend.Models.Api;

namespace backend.Services;

public interface ICarbonIntensityClient
{
    Task<GenerationSlot[]> GetGenerationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default);
    Task<IntensitySlot[]> GetIntensityAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default);
}