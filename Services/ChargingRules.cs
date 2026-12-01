namespace backend.Services;

public static class ChargingRules
{
    public const int MinHours = 1;
    public const int MaxHours = 6;
    public const int SlotMinutes = 30;
    public const int SlotsPerHour = 60 / SlotMinutes;
    public const int TopWindowCount = 3;
    public const int MixDays = 3;
    public const int WindowDays = 2;

    public static void EnsureValidHours(int hours)
    {
        if (hours is < MinHours or > MaxHours)
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.InvalidHours,
                $"Charging time must be between {MinHours} and {MaxHours} full hours.");
    }
}