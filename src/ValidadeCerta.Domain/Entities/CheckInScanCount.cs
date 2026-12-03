namespace ValidadeCerta.Domain.Entities;

public class CheckInScanCount
{
    private CheckInScanCount()
    {
    }

    public Guid StoreId { get; private set; }

    public DateTimeOffset Hour { get; private set; }

    public int Count { get; private set; }

    public static DateTimeOffset HourOf(DateTimeOffset instant)
    {
        var utc = instant.ToUniversalTime();
        return new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, TimeSpan.Zero);
    }
}
