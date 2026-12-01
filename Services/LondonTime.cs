using TimeZoneConverter;

namespace backend.Services;

public static class LondonTime
{
    public static readonly TimeZoneInfo Zone = TZConvert.GetTimeZoneInfo("Europe/London");

    public static DateTime TodayLondon(DateTimeOffset nowUtc) =>
        TimeZoneInfo.ConvertTime(nowUtc, Zone).Date;

    public static DateTimeOffset StartOfDayUtc(DateTime londonDate) =>
        new(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(londonDate.Date, DateTimeKind.Unspecified), Zone), TimeSpan.Zero);

    public static DateTimeOffset LastSlotStartUtc(DateTime firstDay, int days) =>
        StartOfDayUtc(firstDay.AddDays(days)).AddMinutes(-ChargingRules.SlotMinutes);

    public static DateTimeOffset ToLondon(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Zone);
}