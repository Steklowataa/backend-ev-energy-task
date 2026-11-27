using backend.Data;
using backend.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class ChargerService
{
    private readonly AppDbContext _db;

    public ChargerService(AppDbContext db) => _db = db;

    public Task<ChargerDto[]> GetAllAsync(CancellationToken ct = default) =>
        _db.Chargers.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new ChargerDto(c.Id, c.Name, c.Location,  c.Latitude, c.Longitude, c.Speed))
            .ToArrayAsync(ct);
}