namespace backend.Models.Entities;

public class Charger
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int Speed { get; set;} 

}