namespace backend.Models.Api;

public record GenerationMixItem(string Fuel, double Perc);

public record GenerationSlot(
    string From,
    string To,
    GenerationMixItem[] Generationmix
);

public record GenerationResponse(GenerationSlot[] Data);