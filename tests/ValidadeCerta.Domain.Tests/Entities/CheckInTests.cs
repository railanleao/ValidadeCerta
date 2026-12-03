using ValidadeCerta.Domain.Entities;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class CheckInTests
{
    [Fact]
    public void New_store_gets_a_random_url_safe_check_in_token()
    {
        var first = ApprovedStore();
        var second = ApprovedStore();

        Assert.Equal(Store.CheckInTokenLength, first.CheckInToken.Length);
        Assert.True(first.CheckInToken.All(char.IsAsciiLetterOrDigit));
        Assert.NotEqual(first.CheckInToken, second.CheckInToken);
    }

    [Fact]
    public void Rotating_the_token_replaces_it()
    {
        var store = ApprovedStore();
        var previous = store.CheckInToken;

        store.RotateCheckInToken();

        Assert.NotEqual(previous, store.CheckInToken);
        Assert.Equal(Store.CheckInTokenLength, store.CheckInToken.Length);
    }

    [Fact]
    public void Scan_hour_is_truncated_to_the_utc_hour()
    {
        var instant = new DateTimeOffset(2026, 12, 2, 10, 47, 31, TimeSpan.FromHours(-3));

        Assert.Equal(new DateTimeOffset(2026, 12, 2, 13, 0, 0, TimeSpan.Zero), CheckInScanCount.HourOf(instant));
    }
}
