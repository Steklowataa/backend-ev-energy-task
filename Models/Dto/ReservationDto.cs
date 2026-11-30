namespace backend.Models.Dto;

public record CreateReservationRequest(int ChargerId, DateTimeOffset From, int Hours);

public record ReservationDto(
    int Id,
    int ChargerId,
    string ChargerName,
    string ChargerLocation,
    double ChargerLatitude,
    double ChargerLongitude,
    double? ChargerSpeed,
    DateTimeOffset From,
    DateTimeOffset To,
    bool Cancelled
);


public record OccupiedSlotDto(DateTimeOffset From, DateTimeOffset To);