using backend.Models.Dto;

namespace backend.Services;

public interface IOpenChargeMapClient
{
    Task<IReadOnlyList<OcmChargerDto>> GetChargersNearAsync(
        double latitude, double longitude, CancellationToken ct = default);
}