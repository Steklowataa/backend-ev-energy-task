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
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.Property(c => c.Location).HasMaxLength(200).IsRequired();

            e.HasData(
               new Charger { Id = 1, Name = "Charger A1", Location = "London, 10 Downing Street, Westminster", Speed = 22 },
                new Charger { Id = 2, Name = "Charger B2", Location = "London, Oxford Street 200, West End", Speed = 22 },
                new Charger { Id = 3, Name = "Charger C3", Location = "London, King's Cross Station, Euston Road", Speed = 19 },
                new Charger { Id = 4, Name = "Charger D4", Location = "London, Canary Wharf, 1 Canada Square", Speed = 18 },
                new Charger { Id = 5, Name = "Charger E5", Location = "London, Westfield Stratford City, Montfichet Road", Speed = 24 },
                new Charger { Id = 6, Name = "Charger F6", Location = "London, Camden High Street 50, Camden Town", Speed = 22 },
                new Charger { Id = 7, Name = "Charger G7", Location = "London, Brixton Road 100, Brixton", Speed = 19 },
                new Charger { Id = 8, Name = "Charger H8", Location = "London, Heathrow Airport, Terminal 5", Speed = 20 });
        });

        b.Entity<Reservation>(e =>
        {
            e.HasIndex(r => new { r.ClientId, r.StartUtc });
            e.HasIndex(r => new { r.ChargerId, r.StartUtc });
            e.HasOne(r => r.Charger).WithMany().HasForeignKey(r => r.ChargerId);
        });
    }
}