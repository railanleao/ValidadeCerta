namespace ValidadeCerta.Web.Common;

public sealed class BusinessClock(TimeProvider timeProvider)
{
    public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Belem");

    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(UtcNow, TimeZone);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);
}
