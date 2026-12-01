using backend.Data;
using backend.Models.Dto;
using backend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Services;

public class ReservationService
{
    private const string ExclusionViolationSqlState = "23P01";
    private const string SlotTakenMessage = "This charger is already reserved for the selected time.";

    private readonly AppDbContext _db;
    private readonly TimeProvider _time;

    public ReservationService(AppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<ReservationDto> CreateAsync(Guid clientId, CreateReservationRequest req, CancellationToken ct = default)
    {
        ChargingRules.EnsureValidHours(req.Hours);

        var start = req.From.UtcDateTime;
        var end = start.AddHours(req.Hours);
        var now = Now();

        EnsureNotInPast(start, now);

        var charger = await _db.Chargers.FindAsync(new object[] { req.ChargerId }, ct)
            ?? throw ChargerNotFound();

        if (await IsChargerTakenAsync(charger.Id, start, end, ct))
            throw SlotTaken();

        var reservation = new Reservation
        {
            ClientId = clientId,
            ChargerId = charger.Id,
            StartUtc = start,
            EndUtc = end,
            CreatedAtUtc = now
        };
        _db.Reservations.Add(reservation);

        await SaveReservationAsync(ct);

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
        // another client's reservation is reported as not found
        var reservation = await _db.Reservations
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.ClientId == clientId, ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.ReservationNotFound, "Reservation not found.");

        // cancelling is idempotent
        if (reservation.CancelledAtUtc != null)
            return;

        var now = Now();
        if (reservation.EndUtc <= now)
            throw new ApiException(StatusCodes.Status400BadRequest, ErrorCodes.ReservationFinished, "A finished reservation cannot be cancelled.");

        reservation.CancelledAtUtc = now;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ChargerDto[]> GetAvailableChargersAsync(DateTimeOffset from, int hours, CancellationToken ct = default)
    {
        ChargingRules.EnsureValidHours(hours);

        var start = from.UtcDateTime;
        var end = start.AddHours(hours);

        EnsureNotInPast(start, Now());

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
            throw ChargerNotFound();

        var now = Now();
        var slots = await _db.Reservations.AsNoTracking()
            .Where(r => r.ChargerId == chargerId && r.CancelledAtUtc == null && r.EndUtc > now)
            .OrderBy(r => r.StartUtc)
            .Select(r => new { r.StartUtc, r.EndUtc })
            .ToListAsync(ct);

        return slots.Select(s => new OccupiedSlotDto(ToLondon(s.StartUtc), ToLondon(s.EndUtc))).ToArray();
    }

    private Task<bool> IsChargerTakenAsync(int chargerId, DateTime start, DateTime end, CancellationToken ct) =>
        _db.Reservations.AnyAsync(r =>
            r.ChargerId == chargerId &&
            r.CancelledAtUtc == null &&
            r.StartUtc < end && r.EndUtc > start, ct);

    private async Task SaveReservationAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: ExclusionViolationSqlState })
        {
            throw SlotTaken();
        }
    }

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;

    private static void EnsureNotInPast(DateTime start, DateTime now)
    {
        if (start < now)
            throw new ApiException(StatusCodes.Status400BadRequest, ErrorCodes.StartInPast, "A reservation cannot start in the past.");
    }

    private static ApiException ChargerNotFound() =>
        new(StatusCodes.Status404NotFound, ErrorCodes.ChargerNotFound, "Charger not found.");

    private static ApiException SlotTaken() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.SlotTaken, SlotTakenMessage);

    private static DateTimeOffset ToLondon(DateTime utc) =>
        LondonTime.ToLondon(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)));

    private static ReservationDto ToDto(Reservation r, Charger c) =>
        new(r.Id, c.Id, c.Name, c.Location, c.Latitude, c.Longitude, c.Speed,
            ToLondon(r.StartUtc), ToLondon(r.EndUtc), r.CancelledAtUtc != null);
}