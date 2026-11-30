using backend.Data;
using backend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class ChargerImportService
{
    private readonly AppDbContext _db;
    private readonly IOpenChargeMapClient _client;

    public ChargerImportService(
        AppDbContext db,
        IOpenChargeMapClient client)
    {
        _db = db;
        _client = client;
    }

    public async Task<int> ImportLondonChargersAsync(
        CancellationToken ct = default)
    {
        var externalChargers =
            await _client.GetLondonChargersAsync(ct);

        var imported = 0;

        foreach (var external in externalChargers)
        {
            var address = external.AddressInfo;

            if (address == null ||
                address.Latitude == 0 ||
                address.Longitude == 0)
            {
                continue;
            }

            var charger = await _db.Chargers
                .FirstOrDefaultAsync(
                    c => c.OpenChargeMapId == external.ID,
                    ct);

            var name = address.Title
                       ?? $"Charger {external.ID}";

            var location = string.Join(", ",
                new[]
                {
                    address.AddressLine1,
                    address.Town,
                    address.StateOrProvince
                }.Where(x => !string.IsNullOrWhiteSpace(x)));

            // Pobieramy maksymalną moc dostępnych złączy
            double? speed = external.Connections?
                .Where(c => c.PowerKW.HasValue)
                .Select(c => c.PowerKW!.Value)
                .DefaultIfEmpty()
                .Max();

            if (speed == 0)
                speed = null;

            if (charger == null)
            {
                // Nowa stacja
                charger = new Charger
                {
                    OpenChargeMapId = external.ID,
                    Name = name,
                    Location = location,
                    Latitude = address.Latitude,
                    Longitude = address.Longitude,
                    Speed = speed
                };

                _db.Chargers.Add(charger);
            }
            else
            {
                // Aktualizacja istniejącej stacji
                charger.Name = name;
                charger.Location = location;
                charger.Latitude = address.Latitude;
                charger.Longitude = address.Longitude;
                charger.Speed = speed;
            }

            imported++;
        }

        await _db.SaveChangesAsync(ct);

        return imported;
    }
}