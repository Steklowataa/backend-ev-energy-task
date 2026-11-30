using backend.Models.Dto;

namespace backend.Services;

public interface IOpenChargeMapClient
{
    Task<List<OcmChargerDto>> GetLondonChargersAsync(
        CancellationToken ct = default);
}