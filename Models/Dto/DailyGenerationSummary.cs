namespace backend.Models.Dto;

using backend.Models.Api;

public record DailyGenerationSummary(
    string Date,
    GenerationMixItem[] AverageMix,
    double CleanEnergyPercent
);