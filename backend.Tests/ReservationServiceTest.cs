using backend.Data;
using backend.Models.Dto;
using backend.Models.Entities;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace backend.Tests;

public class ReservationServiceTests
{
    private static ReservationService CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        db.Chargers.AddRange(
            Enumerable.Range(1, 8).Select(i => new Charger
            {
                Id = i,
                OpenChargeMapId = 1000 + i,
                Name = $"Test Charger {i}",
                Location = $"London Test Street {i}",
                Latitude = 51.50 + (i * 0.01),
                Longitude = -0.12 - (i * 0.01),
                Speed = 22.0
            })
        );
        db.SaveChanges();
        return new ReservationService(db);
    }

    private static DateTimeOffset Tomorrow(int hour) =>
        new(DateTime.UtcNow.Date.AddDays(1).AddHours(hour), TimeSpan.Zero);

    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();

    [Fact]
    public async Task Creates_reservation()
    {
        var service = CreateService();
        var result = await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));

        Assert.Equal(Tomorrow(17), result.To);
        Assert.False(result.Cancelled);
    }

    [Fact]
    public async Task Rejects_start_in_the_past()
    {
        var service = CreateService();
        var ex = await Assert.ThrowsAsync<ReservationException>(() =>
            service.CreateAsync(Alice, new CreateReservationRequest(1, DateTimeOffset.UtcNow.AddHours(-1), 2)));
        Assert.Equal(400, ex.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task Rejects_invalid_duration(int hours)
    {
        var service = CreateService();
        var ex = await Assert.ThrowsAsync<ReservationException>(() =>
            service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(10), hours)));
        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Rejects_unknown_charger()
    {
        var service = CreateService();
        var ex = await Assert.ThrowsAsync<ReservationException>(() =>
            service.CreateAsync(Alice, new CreateReservationRequest(999, Tomorrow(10), 2)));
        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task Rejects_overlap_on_same_charger()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));

        var ex = await Assert.ThrowsAsync<ReservationException>(() =>
            service.CreateAsync(Bob, new CreateReservationRequest(1, Tomorrow(16), 2)));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Allows_same_time_on_different_charger()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));

        var result = await service.CreateAsync(Bob, new CreateReservationRequest(2, Tomorrow(14), 3));
        Assert.Equal(2, result.ChargerId);
    }

    [Fact]
    public async Task Allows_back_to_back_reservations()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3)); // 14-17

        var result = await service.CreateAsync(Bob, new CreateReservationRequest(1, Tomorrow(17), 1));
        Assert.Equal(Tomorrow(17), result.From);
    }

    [Fact]
    public async Task Cancelled_reservation_frees_the_slot()
    {
        var service = CreateService();
        var created = await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));
        await service.CancelAsync(Alice, created.Id);

        var again = await service.CreateAsync(Bob, new CreateReservationRequest(1, Tomorrow(14), 3));
        Assert.NotEqual(created.Id, again.Id);
    }

    [Fact]
    public async Task Cannot_cancel_someone_elses_reservation()
    {
        var service = CreateService();
        var created = await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));

        var ex = await Assert.ThrowsAsync<ReservationException>(() => service.CancelAsync(Bob, created.Id));
        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task Lists_only_own_reservations()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(10), 2));
        await service.CreateAsync(Bob, new CreateReservationRequest(2, Tomorrow(10), 2));

        var mine = await service.GetForClientAsync(Alice);
        Assert.Single(mine);
        Assert.Equal(1, mine[0].ChargerId);
    }


    [Fact]
    public async Task Available_returns_all_chargers_when_nothing_is_reserved()
    {
        var service = CreateService();

        var result = await service.GetAvailableChargersAsync(Tomorrow(14), 3);

        Assert.Equal(8, result.Length);
    }

    [Fact]
    public async Task Available_excludes_charger_with_overlapping_reservation()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3)); // 14-17

        var result = await service.GetAvailableChargersAsync(Tomorrow(15), 2); // 15-17

        Assert.DoesNotContain(result, c => c.Id == 1);
        Assert.Equal(7, result.Length);
    }

    [Fact]
    public async Task Available_excludes_charger_when_query_overlaps_reservation_start()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3)); // 14-17

        var result = await service.GetAvailableChargersAsync(Tomorrow(12), 3); // 12-15

        Assert.DoesNotContain(result, c => c.Id == 1);
    }

    [Fact]
    public async Task Available_includes_charger_when_terms_only_touch()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3)); // 14-17

        var after = await service.GetAvailableChargersAsync(Tomorrow(17), 2);  // zaczyna się, gdy tamta się kończy
        var before = await service.GetAvailableChargersAsync(Tomorrow(11), 3); // kończy się, gdy tamta się zaczyna

        Assert.Contains(after, c => c.Id == 1);
        Assert.Contains(before, c => c.Id == 1);
    }

    [Fact]
    public async Task Available_includes_charger_again_after_cancellation()
    {
        var service = CreateService();
        var created = await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));
        await service.CancelAsync(Alice, created.Id);

        var result = await service.GetAvailableChargersAsync(Tomorrow(14), 3);

        Assert.Contains(result, c => c.Id == 1);
        Assert.Equal(8, result.Length);
    }

    [Fact]
    public async Task Available_other_chargers_are_not_affected()
    {
        var service = CreateService();
        await service.CreateAsync(Alice, new CreateReservationRequest(1, Tomorrow(14), 3));
        await service.CreateAsync(Bob, new CreateReservationRequest(2, Tomorrow(14), 3));

        var result = await service.GetAvailableChargersAsync(Tomorrow(14), 3);

        Assert.Equal(6, result.Length);
        Assert.DoesNotContain(result, c => c.Id == 1 || c.Id == 2);
    }

    [Fact]
    public async Task Available_rejects_start_in_the_past()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReservationException>(() =>
            service.GetAvailableChargersAsync(DateTimeOffset.UtcNow.AddHours(-1), 2));

        Assert.Equal(400, ex.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task Available_rejects_invalid_hours(int hours)
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ReservationException>(() =>
            service.GetAvailableChargersAsync(Tomorrow(10), hours));

        Assert.Equal(400, ex.StatusCode);
    }
}