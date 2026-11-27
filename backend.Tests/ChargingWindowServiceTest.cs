using backend.Models.Api;
using backend.Services;
using Xunit;

namespace backend.Tests;

public class FakeClient : ICarbonIntensityClient
{
    private readonly GenerationSlot[] _slots;
    public FakeClient(GenerationSlot[] slots) => _slots = slots;

    public Task<GenerationSlot[]> GetGenerationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
        => Task.FromResult(_slots);

    public Task<IntensitySlot[]> GetIntensityAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
        => throw new NotImplementedException();
}

public class ChargingWindowServiceTests
{
    private static GenerationSlot Slot(DateTime startUtc, double wind) =>
        new(startUtc.ToString("yyyy-MM-dd'T'HH:mm'Z'"),
            startUtc.AddMinutes(30).ToString("yyyy-MM-dd'T'HH:mm'Z'"),
            new[] { new GenerationMixItem("wind", wind), new GenerationMixItem("gas", 100 - wind) });

    private static GenerationSlot[] Slots(DateTime start, params double[] values) =>
        values.Select((v, i) => Slot(start.AddMinutes(30 * i), v)).ToArray();

    [Fact]
    public async Task Finds_best_window_across_midnight()
    {
        var start = new DateTime(2026, 11, 27, 22, 30, 0, DateTimeKind.Utc);
        var service = new ChargingWindowService(new FakeClient(Slots(start, 10, 80, 90, 85, 95, 20)));

        var result = await service.GetBestWindowsAsync(2);

        Assert.Equal(1, result[0].Rank);
        Assert.Equal(87.5, result[0].CleanEnergyPercent);
        Assert.Equal(new DateTime(2026, 11, 27, 23, 0, 0, DateTimeKind.Utc), result[0].From.UtcDateTime);
        Assert.Equal(new DateTime(2026, 11, 28, 1, 0, 0, DateTimeKind.Utc), result[0].To.UtcDateTime);
    }

    [Fact]
    public async Task Returns_non_overlapping_top3_in_descending_order()
    {
        var start = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc);
        var values = new double[] { 90, 90, 10, 10, 80, 80, 10, 10, 70, 70, 10, 10 };
        var service = new ChargingWindowService(new FakeClient(Slots(start, values)));

        var result = await service.GetBestWindowsAsync(1);

        Assert.Equal(3, result.Length);
        Assert.Equal(new[] { 90.0, 80.0, 70.0 }, result.Select(r => r.CleanEnergyPercent));
        Assert.Equal(new[] { 1, 2, 3 }, result.Select(r => r.Rank));

        for (var i = 0; i < result.Length; i++)
            for (var j = i + 1; j < result.Length; j++)
                Assert.True(result[i].To <= result[j].From || result[j].To <= result[i].From);
    }

    [Fact]
    public async Task Throws_when_not_enough_data()
    {
        var start = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc);
        var service = new ChargingWindowService(new FakeClient(Slots(start, 50, 50)));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetBestWindowsAsync(3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public async Task Rejects_invalid_hours(int hours)
    {
        var service = new ChargingWindowService(new FakeClient(Array.Empty<GenerationSlot>()));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetBestWindowsAsync(hours));
    }
    
    [Fact]
    public async Task Window_length_matches_requested_hours()
    {
        var start = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc);
        var service = new ChargingWindowService(new FakeClient(Slots(start, Enumerable.Repeat(50.0, 24).ToArray())));

        var result = await service.GetBestWindowsAsync(3);

        Assert.All(result, w => Assert.Equal(TimeSpan.FromHours(3), w.To - w.From));
    }

    [Fact]
    public async Task Tie_picks_the_earliest_window()
    {
        var start = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc);
        var service = new ChargingWindowService(new FakeClient(Slots(start, Enumerable.Repeat(50.0, 8).ToArray())));

        var result = await service.GetBestWindowsAsync(1);

        Assert.Equal(start, result[0].From.UtcDateTime);
        Assert.Equal(1, result[0].Rank);
    }

    [Fact]
    public async Task Returns_fewer_than_three_when_no_more_non_overlapping_windows_fit()
    {
        var start = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc);
        var service = new ChargingWindowService(new FakeClient(Slots(start, 10, 20, 30, 40)));

        var result = await service.GetBestWindowsAsync(1);

        Assert.Equal(2, result.Length);
        Assert.Equal(35, result[0].CleanEnergyPercent); 
        Assert.Equal(15, result[1].CleanEnergyPercent); 
    }

    [Fact]
    public async Task Sorts_slots_by_time_before_searching()
    {
        var start = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc);
        var shuffled = Slots(start, 10, 90, 90, 10).Reverse().ToArray();
        var service = new ChargingWindowService(new FakeClient(shuffled));

        var result = await service.GetBestWindowsAsync(1);

        Assert.Equal(90, result[0].CleanEnergyPercent);
        Assert.Equal(start.AddMinutes(30), result[0].From.UtcDateTime);
    }

    [Fact]
    public async Task Returns_times_in_london_offset()
    {
    // lipiec: Londyn to UTC+1
        var start = new DateTime(2026, 7, 15, 10, 0, 0, DateTimeKind.Utc);
        var service = new ChargingWindowService(new FakeClient(Slots(start, 50, 50)));

        var result = await service.GetBestWindowsAsync(1);

        Assert.Equal(TimeSpan.FromHours(1), result[0].From.Offset);
        Assert.Equal(11, result[0].From.Hour);
    }
}