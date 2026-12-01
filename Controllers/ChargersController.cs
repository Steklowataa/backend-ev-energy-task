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

    [HttpGet]
    public async Task<ActionResult<ChargerDto[]>> GetAll(CancellationToken ct) =>
        Ok(await _chargers.GetAllAsync(ct));

    // GET /api/chargers/available?from=2026-11-29T13:00:00Z&hours=3
    [HttpGet("available")]
    public async Task<ActionResult<ChargerDto[]>> GetAvailable(
        [FromQuery] DateTimeOffset from, [FromQuery] int hours, CancellationToken ct) =>
        Ok(await _reservations.GetAvailableChargersAsync(from, hours, ct));

    [HttpGet("{id:int}/occupied")]
    public async Task<ActionResult<OccupiedSlotDto[]>> GetOccupied(int id, CancellationToken ct) =>
        Ok(await _reservations.GetOccupiedAsync(id, ct));
}