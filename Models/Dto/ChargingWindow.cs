namespace backend.Models.Dto;

public record ChargingWindow(
    int Rank,
    DateTimeOffset From,
    DateTimeOffset To,
    double CleanEnergyPercent
);