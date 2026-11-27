using backend.Models.Dto;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController : ControllerBase
{
    private const string ClientIdHeader = "X-Client-Id";
    private readonly ReservationService _service;

    public ReservationsController(ReservationService service) => _service = service;

    // POST api/reservations
    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create([FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        if (!TryGetClientId(out var clientId))
            return BadRequest(new { error = $"Brak lub nieprawidłowy nagłówek {ClientIdHeader} (oczekiwany GUID)." });

        try
        {
            var created = await _service.CreateAsync(clientId, request, ct);
            return Created($"/api/reservations/{created.Id}", created);
        }
        catch (ReservationException ex) { return StatusCode(ex.StatusCode, new { error = ex.Message }); }
    }

    // GET api/reservations
    [HttpGet]
    public async Task<ActionResult<ReservationDto[]>> GetMine(CancellationToken ct)
    {
        if (!TryGetClientId(out var clientId))
            return BadRequest(new { error = $"Brak lub nieprawidłowy nagłówek {ClientIdHeader} (oczekiwany GUID)." });

        return Ok(await _service.GetForClientAsync(clientId, ct));
    }

    // api/reservations/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        if (!TryGetClientId(out var clientId))
            return BadRequest(new { error = $"Brak lub nieprawidłowy nagłówek {ClientIdHeader} (oczekiwany GUID)." });

        try
        {
            await _service.CancelAsync(clientId, id, ct);
            return NoContent();
        }
        catch (ReservationException ex) { return StatusCode(ex.StatusCode, new { error = ex.Message }); }
    }

    private bool TryGetClientId(out Guid clientId) =>
        Guid.TryParse(Request.Headers[ClientIdHeader].FirstOrDefault(), out clientId);
}