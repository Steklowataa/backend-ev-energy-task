using System.Net.Http.Json;
using System.Text.Json;
using backend.Models.Api;

namespace backend.Services;

public class CarbonIntensityClient : ICarbonIntensityClient
{
    private const string DateFormat = "yyyy-MM-dd'T'HH:mm'Z'";

    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public CarbonIntensityClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _baseUrl = (configuration["CarbonIntensityApi:BaseUrl"]
            ?? throw new InvalidOperationException("Missing configuration: CarbonIntensityApi:BaseUrl"))
            .TrimEnd('/');
    }

    public async Task<GenerationSlot[]> GetGenerationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
    {
        var response = await GetAsync<GenerationResponse>("generation", fromUtc, toUtc, ct);
        return response.Data ?? Array.Empty<GenerationSlot>();
    }

    public async Task<IntensitySlot[]> GetIntensityAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
    {
        var response = await GetAsync<IntensityResponse>("intensity", fromUtc, toUtc, ct);
        return response.Data ?? Array.Empty<IntensitySlot>();
    }

    private async Task<T> GetAsync<T>(string resource, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct)
    {
        var from = fromUtc.UtcDateTime.ToString(DateFormat);
        var to = toUtc.UtcDateTime.ToString(DateFormat);
        var url = $"{_baseUrl}/{resource}/{from}/{to}";

        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<T>(_jsonOptions, ct);
        return result ?? throw new InvalidOperationException("Carbon Intensity API returned an empty response.");
    }
}