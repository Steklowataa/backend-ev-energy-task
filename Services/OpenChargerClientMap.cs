using System.Globalization;
using System.Net.Http.Json;
using backend.Models.Dto;
using backend.Options;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace backend.Services;

public class OpenChargeMapClient : IOpenChargeMapClient
{
    private readonly HttpClient _http;
    private readonly OpenChargeMapOptions _options;

    public OpenChargeMapClient(HttpClient http, IOptions<OpenChargeMapOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<OcmChargerDto>> GetChargersNearAsync(
        double latitude, double longitude, CancellationToken ct = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["output"] = "json",
            ["countrycode"] = "GB",
            ["latitude"] = latitude.ToString(CultureInfo.InvariantCulture),
            ["longitude"] = longitude.ToString(CultureInfo.InvariantCulture),
            ["distance"] = _options.RadiusKm.ToString(CultureInfo.InvariantCulture),
            ["distanceunit"] = "KM",
            ["maxresults"] = _options.ResultsPerCenter.ToString(CultureInfo.InvariantCulture),
            ["compact"] = "true",
            ["verbose"] = "false"
        };

        var result = await _http.GetFromJsonAsync<List<OcmChargerDto>>(QueryHelpers.AddQueryString("poi", query), ct);
        return result ?? new List<OcmChargerDto>();
    }
}