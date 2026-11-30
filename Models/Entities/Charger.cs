namespace backend.Models.Entities;

public class Charger
{
    public int Id { get; set; }
    public int? OpenChargeMapId { get; set; }
    public string Name { get; set; } = null!;
    public string Location { get; set; } = null!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Speed { get; set; }
}