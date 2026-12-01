using System.Globalization;
using backend.Models;
using backend.Models.Api;
using backend.Models.Dto;

namespace backend.Services;

public class ChargingWindowService
{
    private readonly ICarbonIntensityClient _client;
    private readonly TimeProvider _time;

    public ChargingWindowService(ICarbonIntensityClient client, TimeProvider time)
    {
        _client = client;
        _time = time;
    }

    public async Task<ChargingWindow[]> GetBestWindowsAsync(int hours, CancellationToken ct = default)
    {
        ChargingRules.EnsureValidHours(hours);

        var tomorrow = LondonTime.TodayLondon(_time.GetUtcNow()).AddDays(1);
        var from = LondonTime.StartOfDayUtc(tomorrow);
        var to = LondonTime.LastSlotStartUtc(tomorrow, ChargingRules.WindowDays);

        var slots = (await _client.GetGenerationAsync(from, to, ct))
            .OrderBy(s => ParseUtc(s.From))
            .ToArray();

        var windowSize = hours * ChargingRules.SlotsPerHour;
        if (slots.Length < windowSize)
            throw new UpstreamDataException("Not enough forecast data to find a charging window.");

        var sums = CalculateWindowSums(CleanSharePerSlot(slots), windowSize);

        return PickBestNonOverlapping(sums, windowSize)
            .Select((start, i) => ToWindow(i + 1, slots, start, windowSize, sums[start]))
            .ToArray();
    }

    private static double[] CleanSharePerSlot(GenerationSlot[] slots) =>
        slots
            .Select(s => s.Generationmix.Where(m => FuelTypes.Clean.Contains(m.Fuel)).Sum(m => m.Perc))
            .ToArray();

    // sliding window: each sum reuses the previous one
    private static double[] CalculateWindowSums(double[] values, int windowSize)
    {
        var sums = new double[values.Length - windowSize + 1];
        sums[0] = values.Take(windowSize).Sum();
        for (var i = 1; i < sums.Length; i++)
            sums[i] = sums[i - 1] + values[i + windowSize - 1] - values[i - 1];
        return sums;
    }

    private static List<int> PickBestNonOverlapping(double[] sums, int windowSize)
    {
        var chosen = new List<int>();
        var ranked = Enumerable.Range(0, sums.Length).OrderByDescending(i => sums[i]).ThenBy(i => i);

        foreach (var start in ranked)
        {
            if (chosen.Any(c => Math.Abs(c - start) < windowSize))
                continue;
            chosen.Add(start);
            if (chosen.Count == ChargingRules.TopWindowCount)
                break;
        }

        return chosen;
    }

    private static ChargingWindow ToWindow(int rank, GenerationSlot[] slots, int start, int windowSize, double sum) =>
        new(
            rank,
            LondonTime.ToLondon(ParseUtc(slots[start].From)),
            LondonTime.ToLondon(ParseUtc(slots[start + windowSize - 1].To)),
            Math.Round(sum / windowSize, 1));

    private static DateTimeOffset ParseUtc(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}