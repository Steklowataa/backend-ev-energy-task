using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using backend.Models.Dto;
using backend.Models.Entities;
using backend.Data;

public static class DbSeeder
{
    public static async Task SeedChargersAsync(AppDbContext context, HttpClient httpClient, string apiKey)
    {
        if (await context.Chargers.AnyAsync())
            return;

        // Punkty rozmieszczone w różnych częściach Londynu (Centrum, Północ, Wschód, Południe, Zachód)
        var londonDistricts = new (double Lat, double Lon)[]
        {
            (51.5074, -0.1278), // Westminster / Centrum
            (51.5390, -0.1426), // Camden Town (Północ)
            (51.5054, -0.0235), // Canary Wharf (Wschód)
            (51.4613, -0.1156), // Brixton (Południe)
            (51.4945, -0.2130), // Hammersmith / Kensington (Zachód)
            (51.4769, -0.0005), // Greenwich (Południowy Wschód)
            (51.5465, -0.1058)  // Islington / Highbury (Północny Wschód)
        };

        var allOcmItems = new List<OcmChargerDto>();
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        foreach (var (lat, lon) in londonDistricts)
        {
            var url = $"https://api.openchargemap.io/v3/poi/?output=json&latitude={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&distance=3&distanceunit=KM&maxresults=4&compact=true&verbose=false&key={apiKey}";

            var response = await httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                continue;

            var json = await response.Content.ReadAsStringAsync();
            var items = JsonSerializer.Deserialize<List<OcmChargerDto>>(json, jsonOptions);
            if (items != null)
                allOcmItems.AddRange(items);
        }

        // Odfiltrowujemy ewentualne duplikaty i ograniczamy całość do 25 unikalnych lokalizacji
        var chargers = allOcmItems
            .GroupBy(x => x.ID)
            .Select(g => g.First())
            .Where(x => x.AddressInfo != null)
            .Take(25)
            .Select(x => new Charger
            {
                OpenChargeMapId = x.ID,
                Name = x.AddressInfo!.Title ?? $"Charger #{x.ID}",
                Location = string.Join(", ", new[]
                {
                    x.AddressInfo.Town,
                    x.AddressInfo.AddressLine1
                }.Where(s => !string.IsNullOrWhiteSpace(s))),
                Latitude = x.AddressInfo.Latitude,
                Longitude = x.AddressInfo.Longitude,
                Speed = x.Connections?.Max(c => c.PowerKW)
            })
            .ToList();

        await context.Chargers.AddRangeAsync(chargers);
        await context.SaveChangesAsync();
    }
}