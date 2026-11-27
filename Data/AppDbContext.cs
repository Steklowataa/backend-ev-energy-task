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
               new Charger { Id = 1, Name = "Charger A1", Location = "London, 10 Downing Street, Westminster", Speed = 22, Latitude = 51.5034, Longitude = -0.1276 },
                new Charger { Id = 2, Name = "Charger B2", Location = "London, Oxford Street 200, West End", Speed = 22 , Latitude = 51.5152, Longitude = -0.1419},
                new Charger { Id = 3, Name = "Charger C3", Location = "London, King's Cross Station, Euston Road", Speed = 19, Latitude = 51.5308, Longitude = -0.1238  },
                new Charger { Id = 4, Name = "Charger D4", Location = "London, Canary Wharf, 1 Canada Square", Speed = 18, Latitude = 51.5049, Longitude = -0.0195 },
                new Charger { Id = 5, Name = "Charger E5", Location = "London, Westfield Stratford City, Montfichet Road", Speed = 24,  Latitude = 51.5430, Longitude = -0.0090  },
                new Charger { Id = 6, Name = "Charger F6", Location = "London, Camden High Street 50, Camden Town", Speed = 22, Latitude = 51.5392, Longitude = -0.1426 },
                new Charger { Id = 7, Name = "Charger G7", Location = "London, Brixton Road 100, Brixton", Speed = 19, Latitude = 51.4613, Longitude = -0.1156  },
                new Charger { Id = 8, Name = "Charger H8", Location = "London, Heathrow Airport, Terminal 5", Speed = 20, Latitude = 51.4723, Longitude = -0.4885  });
        });

        b.Entity<Reservation>(e =>
        {
            e.HasIndex(r => new { r.ClientId, r.StartUtc });
            e.HasIndex(r => new { r.ChargerId, r.StartUtc });
            e.HasOne(r => r.Charger).WithMany().HasForeignKey(r => r.ChargerId);
        });
    }
}