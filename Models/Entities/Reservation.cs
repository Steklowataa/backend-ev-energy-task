namespace backend.Models.Entities;

public class Reservation
{
    public int Id { get; set; }
    public Guid ClientId { get; set; }
    public int ChargerId { get; set; }
    public Charger Charger { get; set; } = null!;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}