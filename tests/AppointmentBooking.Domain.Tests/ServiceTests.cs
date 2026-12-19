namespace AppointmentBooking.Domain.Tests;

public class ServiceTests
{
    [Fact]
    public void Service_with_zero_duration_is_refused()
    {
        Assert.Throws<ArgumentException>(() => { new Service("Haircut", TimeSpan.Zero); });
    }

    [Fact]
    public void Service_with_negative_duration_is_refused()
    {
        Assert.Throws<ArgumentException>(() => { new Service("Haircut", TimeSpan.FromMinutes(-30)); });
    }

    [Fact]
    public void Service_keeps_its_duration()
    {
        var service = new Service("Haircut", TimeSpan.FromMinutes(60));

        Assert.Equal(TimeSpan.FromMinutes(60), service.Duration);
    }
}
