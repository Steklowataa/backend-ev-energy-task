using backend.Models.Dto;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api")]
public class EnergyController : ControllerBase
{
    private readonly GenerationMixService _generationMixService;
    private readonly ChargingWindowService _chargingWindowService;

    public EnergyController(GenerationMixService generationMixService, ChargingWindowService chargingWindowService)
    {
        _generationMixService = generationMixService;
        _chargingWindowService = chargingWindowService;
    }

    // api/generation-mix
    [HttpGet("generation-mix")]
    [ProducesResponseType(typeof(DailyGenerationSummary[]), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<DailyGenerationSummary[]>> GetGenerationMix(CancellationToken ct)
    {
        try
        {
            return Ok(await _generationMixService.GetThreeDaySummaryAsync(ct));
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = "Nie udało się pobrać danych z Carbon Intensity API." });
        }
    }


    // api/charging-window?hours=3
    [HttpGet("charging-window")]
    [ProducesResponseType(typeof(ChargingWindow[]), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<ChargingWindow[]>> GetChargingWindows([FromQuery] int hours, CancellationToken ct)
    {
        if (hours < 1 || hours > 6)
            return BadRequest(new { error = "Parametr 'hours' musi być liczbą całkowitą od 1 do 6." });

        try
        {
            return Ok(await _chargingWindowService.GetBestWindowsAsync(hours, ct));
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = "Nie udało się pobrać danych z Carbon Intensity API." });
        }
    }
}