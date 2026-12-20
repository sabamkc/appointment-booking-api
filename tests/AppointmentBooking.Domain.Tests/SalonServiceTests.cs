namespace AppointmentBooking.Domain.Tests;

public class SalonServiceTests
{
    [Fact]
    public void Service_with_zero_duration_is_refused()
    {
        Assert.Throws<ArgumentException>(() => { new SalonService("Haircut", TimeSpan.Zero); });
    }

    [Fact]
    public void Service_with_negative_duration_is_refused()
    {
        Assert.Throws<ArgumentException>(() => { new SalonService("Haircut", TimeSpan.FromMinutes(-30)); });
    }

    [Fact]
    public void Service_keeps_its_duration()
    {
        var service = new SalonService("Haircut", TimeSpan.FromMinutes(60));

        Assert.Equal(TimeSpan.FromMinutes(60), service.Duration);
    }

    [Fact]
    public void Two_services_with_the_same_details_get_different_ids()
    {
        var first = new SalonService("Haircut", TimeSpan.FromMinutes(60));
        var second = new SalonService("Haircut", TimeSpan.FromMinutes(60));

        Assert.NotEqual(first.Id, second.Id);
    }
}
