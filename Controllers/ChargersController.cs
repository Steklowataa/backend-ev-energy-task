using backend.Models.Dto;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/chargers")]
public class ChargersController : ControllerBase
{
    private readonly ChargerService _chargers;
    private readonly ReservationService _reservations;

    public ChargersController(ChargerService chargers, ReservationService reservations)
    {
        _chargers = chargers;
        _reservations = reservations;
    }

    // api/chargers
    [HttpGet]
    public async Task<ActionResult<ChargerDto[]>> GetAll(CancellationToken ct) =>
        Ok(await _chargers.GetAllAsync(ct));

    // api/chargers/1/occupied
    [HttpGet("{id:int}/occupied")]
    public async Task<ActionResult<OccupiedSlotDto[]>> GetOccupied(int id, CancellationToken ct)
    {
        try { return Ok(await _reservations.GetOccupiedAsync(id, ct)); }
        catch (ReservationException ex) { return StatusCode(ex.StatusCode, new { error = ex.Message }); }
    }

    // GET /api/chargers/available?from=2026-11-28T14:00:00Z&hours=3
    [HttpGet("available")]
    public async Task<ActionResult<ChargerDto[]>> GetAvailable([FromQuery] DateTimeOffset from, [FromQuery] int hours, CancellationToken ct)
    {
        try { return Ok(await _reservations.GetAvailableChargersAsync(from, hours, ct)); }
        catch (ReservationException ex) { return StatusCode(ex.StatusCode, new { error = ex.Message }); }
    }
}