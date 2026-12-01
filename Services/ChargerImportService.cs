using backend.Data;
using backend.Models.Dto;
using backend.Models.Entities;
using backend.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace backend.Services;

public class ChargerImportService
{
    private const int MaxNameLength = 100;
    private const int MaxLocationLength = 200;

    private readonly AppDbContext _db;
    private readonly IOpenChargeMapClient _client;
    private readonly OpenChargeMapOptions _options;
    private readonly ILogger<ChargerImportService> _logger;

    public ChargerImportService(
        AppDbContext db,
        IOpenChargeMapClient client,
        IOptions<OpenChargeMapOptions> options,
        ILogger<ChargerImportService> logger)
    {
        _db = db;
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> ImportAsync(CancellationToken ct = default)
    {
        var external = await FetchUniqueChargersAsync(ct);
        if (external.Count == 0)
        {
            _logger.LogWarning("Open Charge Map returned no usable chargers.");
            return 0;
        }

        var ids = external.Select(x => x.ID).Distinct().ToList();
        var existing = await _db.Chargers
            .Where(c => c.OpenChargeMapId.HasValue && ids.Contains(c.OpenChargeMapId.Value))
            .ToDictionaryAsync(c => c.OpenChargeMapId!.Value, ct);

        foreach (var item in external)
        {
            if (!existing.TryGetValue(item.ID, out var charger))
            {
                charger = new Charger { OpenChargeMapId = item.ID };
                _db.Chargers.Add(charger);
            }

            Apply(charger, item);
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Imported {Count} chargers from Open Charge Map.", external.Count);
        return external.Count;
    }

    private async Task<List<OcmChargerDto>> FetchUniqueChargersAsync(CancellationToken ct)
    {
        var all = new List<OcmChargerDto>();

        foreach (var center in _options.SearchCenters)
        {
            try
            {
                all.AddRange(await _client.GetChargersNearAsync(center.Latitude, center.Longitude, ct));
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Failed to fetch chargers near {Center}.", center.Name);
            }
        }

        return all
            .Where(x => x.AddressInfo is { Latitude: not 0, Longitude: not 0 })
            .GroupBy(x => x.ID)
            .Select(g => g.First())
            .Take(_options.MaxChargers)
            .ToList();
    }

    private static void Apply(Charger charger, OcmChargerDto source)
    {
        var address = source.AddressInfo!;
        var location = string.Join(", ", new[] { address.Town, address.AddressLine1 }.Where(s => !string.IsNullOrWhiteSpace(s)));

        charger.Name = Truncate(address.Title ?? $"Charger #{source.ID}", MaxNameLength);
        charger.Location = Truncate(location, MaxLocationLength);
        charger.Latitude = address.Latitude;
        charger.Longitude = address.Longitude;
        charger.Speed = source.Connections?.Max(c => c.PowerKW); // null when the station has no power data
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}