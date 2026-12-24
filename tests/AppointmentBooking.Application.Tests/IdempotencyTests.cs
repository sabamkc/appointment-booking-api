using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Application.Tests;

public class IdempotencyTests
{
    private static readonly DateTime NowForTests = new DateTime(2026, 12, 17, 9, 0, 0);
    private static readonly Guid CustomerId = Guid.NewGuid();

    [Fact]
    public async Task Same_key_twice_returns_the_same_booking_and_saves_only_once()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);
        var service = OneHourService();
        var schedule = SalonSchedule();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);

        var first = await bookSlot.ExecuteAsync(service, CustomerId,start, schedule, NowForTests, "key-1");
        var second = await bookSlot.ExecuteAsync(service, CustomerId,start, schedule, NowForTests, "key-1");

        Assert.False(first.IsReplay);
        Assert.True(second.IsReplay);
        Assert.Equal(first.Booking.Id, second.Booking.Id);
        Assert.Single(repository.Saved);
    }

    [Fact]
    public async Task Same_key_for_a_different_time_is_refused()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);
        var service = OneHourService();
        var schedule = SalonSchedule();
        await bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 10, 0, 0), schedule, NowForTests, "key-1");

        await Assert.ThrowsAsync<IdempotencyKeyReusedException>(() =>
            bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 11, 0, 0), schedule, NowForTests, "key-1"));

        Assert.Single(repository.Saved);
    }

    [Fact]
    public async Task Bookings_without_a_key_are_not_treated_as_repeats()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);
        var service = OneHourService();
        var schedule = SalonSchedule();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);

        await bookSlot.ExecuteAsync(service, CustomerId,start, schedule, NowForTests);

        await Assert.ThrowsAsync<SlotTakenException>(() =>
            bookSlot.ExecuteAsync(service, CustomerId,start, schedule, NowForTests));

        Assert.Single(repository.Saved);
    }

    private static WeeklySchedule SalonSchedule()
    {
        var schedule = new WeeklySchedule();
        var weekdays = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        };

        foreach (var day in weekdays)
        {
            schedule.SetHours(day, new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        }

        return schedule;
    }

    private static SalonService OneHourService()
    {
        return new SalonService("Haircut", TimeSpan.FromMinutes(60));
    }
}
