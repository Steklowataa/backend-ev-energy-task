namespace backend.Models.Api;

public record Intensity(
    int? Forecast,
    int? Actual,
    string Index
);

public record IntensitySlot(
    string From,
    string To,
    Intensity Intensity
);

public record IntensityResponse(IntensitySlot[] Data);