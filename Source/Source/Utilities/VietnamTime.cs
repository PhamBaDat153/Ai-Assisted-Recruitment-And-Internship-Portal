namespace Source.Utilities;

/// <summary>Các hàm chuyển thời gian UTC sang múi giờ Việt Nam để hiển thị.</summary>
public static class VietnamTime
{
    private static readonly TimeZoneInfo TimeZone = ResolveTimeZone();

    public static DateTime ToUtc(DateTime vietnamTime) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(vietnamTime, DateTimeKind.Unspecified), TimeZone);

    public static DateTime FromUtc(DateTime value)
    {
        DateTime utcValue = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return TimeZoneInfo.ConvertTimeFromUtc(utcValue, TimeZone);
    }

    private static TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            // Linux/macOS dùng tên múi giờ IANA.
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        }
        catch (TimeZoneNotFoundException)
        {
            // Windows dùng tên múi giờ chuẩn của hệ điều hành.
            return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        }
    }
}
