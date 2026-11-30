using System.Net.Http.Json;
using backend.Models.Dto;

namespace backend.Services;

public class OpenChargeMapClient : IOpenChargeMapClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;

    public OpenChargeMapClient(
        HttpClient http,
        IConfiguration configuration)
    {
        _http = http;
        _configuration = configuration;
    }

    public async Task<List<OcmChargerDto>> GetLondonChargersAsync(
        CancellationToken ct = default)
    {
        var latitude = _configuration["OpenChargeMap:Latitude"];
        var longitude = _configuration["OpenChargeMap:Longitude"];
        var distance = _configuration["OpenChargeMap:DistanceKm"];
        var maxResults = _configuration["OpenChargeMap:MaxResults"];

        var url =
            $"poi/?output=json" +
            $"&countrycode=GB" +
            $"&latitude={latitude}" +
            $"&longitude={longitude}" +
            $"&distance={distance}" +
            $"&distanceunit=KM" +
            $"&maxresults={maxResults}" +
            $"&compact=false" +
            $"&verbose=false";

        var result = await _http.GetFromJsonAsync<List<OcmChargerDto>>(
            url,
            cancellationToken: ct);

        return result ?? new List<OcmChargerDto>();
    }
}