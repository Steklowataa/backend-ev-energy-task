using TimeZoneConverter;

namespace backend.Services;

public static class LondonTime
{
    public static readonly TimeZoneInfo Zone = TZConvert.GetTimeZoneInfo("Europe/London");

    public static DateTime TodayLondon() =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Zone).Date;


    public static DateTimeOffset StartOfDayUtc(DateTime londonDate) =>
        new(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(londonDate.Date, DateTimeKind.Unspecified), Zone), TimeSpan.Zero);

    public static DateTimeOffset ToLondon(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Zone);
}