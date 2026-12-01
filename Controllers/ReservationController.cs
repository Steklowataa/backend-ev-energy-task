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

    private Guid ClientId =>
        Guid.TryParse(Request.Headers[ClientIdHeader].FirstOrDefault(), out var id)
            ? id
            : throw new ApiException(400, ErrorCodes.MissingClientId, $"Missing or invalid {ClientIdHeader} header (expected a GUID).");

    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create([FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(ClientId, request, ct);
        return Created($"/api/reservations/{created.Id}", created);
    }

    [HttpGet]
    public async Task<ActionResult<ReservationDto[]>> GetMine(CancellationToken ct) =>
        Ok(await _service.GetForClientAsync(ClientId, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await _service.CancelAsync(ClientId, id, ct);
        return NoContent();
    }
}