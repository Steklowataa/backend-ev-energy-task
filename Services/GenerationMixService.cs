using System.Globalization;
using backend.Models;
using backend.Models.Api;
using backend.Models.Dto;

namespace backend.Services;

public class GenerationMixService
{
    private const int Days = 3;
    private readonly ICarbonIntensityClient _client;

    private readonly TimeProvider _time;

    public GenerationMixService(ICarbonIntensityClient client, TimeProvider time)
    {
        _client = client;
        _time = time;
    }

    public async Task<DailyGenerationSummary[]> GetThreeDaySummaryAsync(CancellationToken ct = default)
    {
        var today = LondonTime.TodayLondon(_time.GetUtcNow());
        var fromUtc = LondonTime.StartOfDayUtc(today);
        var toUtc = LondonTime.LastSlotStartUtc(today, ChargingRules.MixDays);

        var slots = await _client.GetGenerationAsync(fromUtc, toUtc, ct);
        if (slots.Length == 0)
            throw new UpstreamDataException("No generation data available.");

        var lastDay = today.AddDays(Days - 1);

        return slots
            .Select(s => (Day: LondonTime.ToLondon(DateTimeOffset.Parse(s.From, CultureInfo.InvariantCulture)).Date, Slot: s))
            .Where(x => x.Day >= today && x.Day <= lastDay)
            .GroupBy(x => x.Day)
            .OrderBy(g => g.Key)
            .Select(dayGroup => BuildSummary(dayGroup.Key, dayGroup.Select(x => x.Slot)))
            .ToArray();
    }

    private static DailyGenerationSummary BuildSummary(DateTime day, IEnumerable<GenerationSlot> daySlots)
    {
        var rawAverages = daySlots
            .SelectMany(s => s.Generationmix)
            .GroupBy(m => m.Fuel)
            .Select(g => (Fuel: g.Key, Perc: g.Average(m => m.Perc)))
            .ToArray();

        var mix = rawAverages
            .Select(f => new GenerationMixItem(f.Fuel, Math.Round(f.Perc, 1)))
            .ToArray();

        var cleanPercent = Math.Round(
            rawAverages.Where(f => FuelTypes.Clean.Contains(f.Fuel)).Sum(f => f.Perc), 1);

        return new DailyGenerationSummary(day.ToString("yyyy-MM-dd"), mix, cleanPercent);
    }
}