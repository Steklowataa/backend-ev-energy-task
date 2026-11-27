using backend.Data;
using backend.Models.Dto;
using backend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Services;

public class ReservationService
{
    private readonly AppDbContext _db;

    public ReservationService(AppDbContext db) => _db = db;
  
    public async Task<ReservationDto> CreateAsync(Guid clientId, CreateReservationRequest req, CancellationToken ct = default)
    {
        if (req.Hours < 1 || req.Hours > 6)
            throw new ReservationException("Czas rezerwacji musi wynosić od 1 do 6 pełnych godzin.", 400);

        var start = req.From.UtcDateTime;
        var end = start.AddHours(req.Hours);

        if (start < DateTime.UtcNow)
            throw new ReservationException("Rezerwacja nie może zaczynać się w przeszłości.", 400);

        var charger = await _db.Chargers.FindAsync(new object[] { req.ChargerId }, ct)
            ?? throw new ReservationException("Nie znaleziono ładowarki.", 404);

        var overlaps = await _db.Reservations.AnyAsync(r =>
            r.ChargerId == req.ChargerId &&
            r.CancelledAtUtc == null &&
            r.StartUtc < end && r.EndUtc > start, ct);

        if (overlaps)
            throw new ReservationException("Ta ładowarka jest już zarezerwowana w wybranym terminie.", 409);

        var reservation = new Reservation
        {
            ClientId = clientId,
            ChargerId = charger.Id,
            StartUtc = start,
            EndUtc = end,
            CreatedAtUtc = DateTime.UtcNow
        };
        _db.Reservations.Add(reservation);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23P01" })
        {
            throw new ReservationException("Ta ładowarka jest już zarezerwowana w wybranym terminie.", 409);
        }

        return ToDto(reservation, charger);
    }

    public async Task<ReservationDto[]> GetForClientAsync(Guid clientId, CancellationToken ct = default)
    {
        var items = await _db.Reservations.AsNoTracking()
            .Include(r => r.Charger)
            .Where(r => r.ClientId == clientId)
            .OrderByDescending(r => r.StartUtc)
            .ToListAsync(ct);

        return items.Select(r => ToDto(r, r.Charger)).ToArray();
    }

    public async Task CancelAsync(Guid clientId, int reservationId, CancellationToken ct = default)
    {
        // cudze rezerwacje traktujemy jak nieistniejące
        var reservation = await _db.Reservations
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.ClientId == clientId, ct)
            ?? throw new ReservationException("Nie znaleziono rezerwacji.", 404);

        if (reservation.CancelledAtUtc != null)
            return; 

        if (reservation.EndUtc <= DateTime.UtcNow)
            throw new ReservationException("Nie można anulować zakończonej rezerwacji.", 400);

        reservation.CancelledAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ChargerDto[]> GetAvailableChargersAsync(DateTimeOffset from, int hours, CancellationToken ct = default)   
    {
    if (hours < 1 || hours > 6)
        throw new ReservationException("Czas rezerwacji musi wynosić od 1 do 6 pełnych godzin.", 400);

    var start = from.UtcDateTime;
    var end = start.AddHours(hours);

    if (start < DateTime.UtcNow)
        throw new ReservationException("Termin nie może zaczynać się w przeszłości.", 400);

    return await _db.Chargers.AsNoTracking()
        .Where(c => !_db.Reservations.Any(r =>
            r.ChargerId == c.Id &&
            r.CancelledAtUtc == null &&
            r.StartUtc < end && r.EndUtc > start))
        .OrderBy(c => c.Id)
        .Select(c => new ChargerDto(c.Id, c.Name, c.Location, c.Latitude, c.Longitude, c.Speed))
        .ToArrayAsync(ct);
}

    public async Task<OccupiedSlotDto[]> GetOccupiedAsync(int chargerId, CancellationToken ct = default)
    {
        if (!await _db.Chargers.AnyAsync(c => c.Id == chargerId, ct))
            throw new ReservationException("Nie znaleziono ładowarki.", 404);

        var now = DateTime.UtcNow;
        var slots = await _db.Reservations.AsNoTracking()
            .Where(r => r.ChargerId == chargerId && r.CancelledAtUtc == null && r.EndUtc > now)
            .OrderBy(r => r.StartUtc)
            .Select(r => new { r.StartUtc, r.EndUtc })
            .ToListAsync(ct);

        return slots.Select(s => new OccupiedSlotDto(AsUtc(s.StartUtc), AsUtc(s.EndUtc))).ToArray();
    }

    private static DateTimeOffset AsUtc(DateTime d) =>
        LondonTime.ToLondon( new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Utc)));

    private static ReservationDto ToDto(Reservation r, Charger c) =>
        new(r.Id, c.Id, c.Name, c.Location, c.Latitude, c.Longitude, c.Speed, AsUtc(r.StartUtc), AsUtc(r.EndUtc), r.CancelledAtUtc != null);
}