using backend.Models.Api;
using backend.Services;
using Xunit;

namespace backend.Tests;

public class GenerationMixServiceTests
{
    private const string Format = "yyyy-MM-dd'T'HH:mm'Z'";

    private static GenerationSlot Slot(int dayOffset, int minutes, params (string Fuel, double Perc)[] mix)
    {
        var today = LondonTime.TodayLondon(DateTimeOffset.UtcNow);
        var start = LondonTime.StartOfDayUtc(today.AddDays(dayOffset))
            .UtcDateTime.AddMinutes(minutes);

        return new GenerationSlot(
            start.ToString(Format),
            start.AddMinutes(30).ToString(Format),
            mix.Select(m => new GenerationMixItem(m.Fuel, m.Perc)).ToArray());
    }

    private static GenerationMixService CreateService(params GenerationSlot[] slots) =>
        new(new FakeClient(slots), TimeProvider.System);

    private static GenerationSlot[] OneSlotPerDay(params (string Fuel, double Perc)[] mix) =>
        new[] { Slot(0, 0, mix), Slot(1, 0, mix), Slot(2, 0, mix) };

    [Fact]
    public async Task Returns_exactly_three_days_in_order()
    {
        var service = CreateService(OneSlotPerDay(("wind", 50), ("gas", 50)));

        var result = await service.GetThreeDaySummaryAsync();

        var today = LondonTime.TodayLondon(DateTimeOffset.UtcNow);
        Assert.Equal(3, result.Length);
        Assert.Equal(
            new[] { today, today.AddDays(1), today.AddDays(2) }.Select(d => d.ToString("yyyy-MM-dd")),
            result.Select(r => r.Date));
    }

    [Fact]
    public async Task Calculates_average_share_of_each_fuel()
    {
        var service = CreateService(
            Slot(0, 0, ("wind", 40), ("gas", 60)),
            Slot(0, 30, ("wind", 60), ("gas", 40)),
            Slot(1, 0, ("wind", 10), ("gas", 90)),
            Slot(2, 0, ("wind", 10), ("gas", 90)));

        var result = await service.GetThreeDaySummaryAsync();

        var day0 = result[0].AverageMix.ToDictionary(m => m.Fuel, m => m.Perc);
        Assert.Equal(50, day0["wind"]);
        Assert.Equal(50, day0["gas"]);

        var day1 = result[1].AverageMix.ToDictionary(m => m.Fuel, m => m.Perc);
        Assert.Equal(10, day1["wind"]);
        Assert.Equal(90, day1["gas"]);
    }

    [Fact]
    public async Task Clean_percent_sums_only_clean_fuels()
    {
        var service = CreateService(OneSlotPerDay(
            ("biomass", 10), ("nuclear", 20), ("hydro", 5), ("wind", 15), ("solar", 5),
            ("gas", 30), ("coal", 5), ("imports", 5), ("other", 5)));

        var result = await service.GetThreeDaySummaryAsync();

        Assert.All(result, day => Assert.Equal(55, day.CleanEnergyPercent));
    }

    [Fact]
    public async Task Clean_percent_is_computed_from_unrounded_averages()
    {
        var service = CreateService(OneSlotPerDay(
            ("wind", 0.04), ("solar", 0.04), ("hydro", 0.04), ("gas", 99.88)));

        var result = await service.GetThreeDaySummaryAsync();

        Assert.All(result, day => Assert.Equal(0.1, day.CleanEnergyPercent));
    }

    [Fact]
    public async Task Ignores_slots_outside_the_three_day_range()
    {
        var slots = OneSlotPerDay(("wind", 50), ("gas", 50))
            .Append(Slot(3, 0, ("wind", 99), ("gas", 1)))  
            .Append(Slot(-1, 0, ("wind", 99), ("gas", 1))) 
            .ToArray();
        var service = CreateService(slots);

        var result = await service.GetThreeDaySummaryAsync();

        Assert.Equal(3, result.Length);
        Assert.All(result, day => Assert.Equal(50, day.CleanEnergyPercent));
    }

    [Fact]
    public async Task Throws_when_there_is_no_data()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<UpstreamDataException>(() => service.GetThreeDaySummaryAsync());
    }
}