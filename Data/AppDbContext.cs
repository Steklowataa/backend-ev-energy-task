using backend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Charger> Chargers => Set<Charger>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Charger>(e =>
        {
            e.Property(c => c.Name)
                .HasMaxLength(100)
                .IsRequired();

            e.Property(c => c.Location)
                .HasMaxLength(200)
                .IsRequired();

            e.HasIndex(c => c.OpenChargeMapId)
                .IsUnique()
                .HasFilter("\"OpenChargeMapId\" IS NOT NULL");
        });

        b.Entity<Reservation>(e =>
        {
            e.HasIndex(r => new { r.ClientId, r.StartUtc });
            e.HasIndex(r => new { r.ChargerId, r.StartUtc });
            e.HasOne(r => r.Charger).WithMany().HasForeignKey(r => r.ChargerId);
        });
    }
}