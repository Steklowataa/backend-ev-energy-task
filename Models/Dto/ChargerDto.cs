namespace backend.Models.Dto;

public record ChargerDto(int Id, string Name, string Location, double Latitude, double Longitude, double? Speed);