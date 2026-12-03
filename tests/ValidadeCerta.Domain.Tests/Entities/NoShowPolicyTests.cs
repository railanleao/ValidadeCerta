using ValidadeCerta.Domain.Entities;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class NoShowPolicyTests
{
    [Fact]
    public void Two_no_shows_do_not_suspend()
    {
        var consumer = ConfirmedConsumer();

        Assert.False(consumer.ApplyNoShowPolicy(2, Now));
        Assert.True(consumer.CanReserve(Now));
    }

    [Fact]
    public void Three_no_shows_suspend_new_reservations_for_7_days()
    {
        var consumer = ConfirmedConsumer();

        Assert.True(consumer.ApplyNoShowPolicy(3, Now));

        Assert.Equal(Now.AddDays(7), consumer.SuspendedUntil);
        Assert.False(consumer.CanReserve(Now.AddDays(6)));
        Assert.True(consumer.CanReserve(Now.AddDays(7).AddMinutes(1)));
    }

    [Fact]
    public void Suspension_is_not_extended_while_active()
    {
        var consumer = ConfirmedConsumer();
        consumer.ApplyNoShowPolicy(3, Now);

        Assert.False(consumer.ApplyNoShowPolicy(4, Now.AddDays(2)));
        Assert.Equal(Now.AddDays(7), consumer.SuspendedUntil);
    }
}
