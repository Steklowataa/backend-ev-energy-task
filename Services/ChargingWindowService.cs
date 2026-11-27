using System.Globalization;
using backend.Models;
using backend.Models.Dto;

namespace backend.Services;

public class ChargingWindowService
{
    private const int TopCount = 3;
    private readonly ICarbonIntensityClient _client;

    public ChargingWindowService(ICarbonIntensityClient client)
    {
        _client = client;
    }

    public async Task<ChargingWindow[]> GetBestWindowsAsync(int hours, CancellationToken ct = default)
    {
        if (hours < 1 || hours > 6)
            throw new ArgumentOutOfRangeException(nameof(hours), "Hours must be between 1 and 6.");


        var today = LondonTime.TodayLondon();
        var fromUtc = LondonTime.StartOfDayUtc(today.AddDays(1));
        var toUtc = LondonTime.StartOfDayUtc(today.AddDays(3)).AddMinutes(-30);

        var slots = (await _client.GetGenerationAsync(fromUtc, toUtc, ct))
            .OrderBy(s => DateTimeOffset.Parse(s.From, CultureInfo.InvariantCulture))
            .ToArray();

        var windowSize = hours * 2; 

        if (slots.Length < windowSize)
            throw new InvalidOperationException("Not enough forecast data to find a charging window.");

        var cleanPerSlot = slots
            .Select(s => s.Generationmix
                .Where(m => FuelTypes.Clean.Contains(m.Fuel))
                .Sum(m => m.Perc))
            .ToArray();

        var windowCount = slots.Length - windowSize + 1;
        var sums = new double[windowCount];
        sums[0] = cleanPerSlot.Take(windowSize).Sum();
        for (var i = 1; i < windowCount; i++)
            sums[i] = sums[i - 1] + cleanPerSlot[i + windowSize - 1] - cleanPerSlot[i - 1];

        var ranked = Enumerable.Range(0, windowCount)
            .OrderByDescending(i => sums[i])
            .ThenBy(i => i);

        var chosen = new List<int>();
        foreach (var index in ranked)
        {
            if (chosen.Any(c => Math.Abs(c - index) < windowSize))
                continue;

            chosen.Add(index);
            if (chosen.Count == TopCount)
                break;
        }

        return chosen
            .Select((index, i) => new ChargingWindow(
                i + 1,
                LondonTime.ToLondon(DateTimeOffset.Parse(slots[index].From, CultureInfo.InvariantCulture)),
                LondonTime.ToLondon(DateTimeOffset.Parse(slots[index + windowSize - 1].To, CultureInfo.InvariantCulture)),
                Math.Round(sums[index] / windowSize, 1)))
            .ToArray();
    }
}