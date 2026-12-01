using backend.Models.Dto;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api")]
public class EnergyController : ControllerBase
{
    private readonly GenerationMixService _generationMix;
    private readonly ChargingWindowService _chargingWindows;

    public EnergyController(GenerationMixService generationMix, ChargingWindowService chargingWindows)
    {
        _generationMix = generationMix;
        _chargingWindows = chargingWindows;
    }

    [HttpGet("generation-mix")]
    public async Task<ActionResult<DailyGenerationSummary[]>> GetGenerationMix(CancellationToken ct) =>
        Ok(await _generationMix.GetThreeDaySummaryAsync(ct));

    [HttpGet("charging-window")]
    public async Task<ActionResult<ChargingWindow[]>> GetChargingWindows([FromQuery] int hours, CancellationToken ct) =>
        Ok(await _chargingWindows.GetBestWindowsAsync(hours, ct));
}