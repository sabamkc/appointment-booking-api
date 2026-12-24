using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Application.Tests;

public class BookSlotTests
{
    private static readonly DateTime NowForTests = new DateTime(2026, 12, 17, 9, 0, 0);
    private static readonly Guid CustomerId = Guid.NewGuid();

    [Fact]
    public async Task Free_time_is_saved()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);

        await bookSlot.ExecuteAsync(OneHourService(), CustomerId,new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), NowForTests);

        Assert.Single(repository.Saved);
    }

    [Fact]
    public async Task Clashing_time_is_refused_and_only_the_first_booking_is_saved()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);
        var service = OneHourService();
        var schedule = SalonSchedule();
        await bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 10, 0, 0), schedule, NowForTests);

        await Assert.ThrowsAsync<SlotTakenException>(() =>
            bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 10, 30, 0), schedule, NowForTests));

        Assert.Single(repository.Saved);
    }

    [Fact]
    public async Task Broken_rule_is_refused_and_nothing_is_saved()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            bookSlot.ExecuteAsync(OneHourService(), CustomerId,new DateTime(2026, 12, 21, 8, 0, 0), SalonSchedule(), NowForTests));

        Assert.Empty(repository.Saved);
    }

    [Fact]
    public async Task Booking_that_starts_when_another_ends_is_allowed()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);
        var service = OneHourService();
        var schedule = SalonSchedule();
        await bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 10, 0, 0), schedule, NowForTests);

        await bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 11, 0, 0), schedule, NowForTests);

        Assert.Equal(2, repository.Saved.Count);
    }

    [Fact]
    public async Task Cancelled_booking_does_not_block_the_time()
    {
        var repository = new FakeBookingRepository();
        var bookSlot = new BookSlot(repository);
        var service = OneHourService();
        var schedule = SalonSchedule();
        await bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 10, 0, 0), schedule, NowForTests);
        repository.Saved[0].Cancel(NowForTests);

        await bookSlot.ExecuteAsync(service, CustomerId,new DateTime(2026, 12, 21, 10, 0, 0), schedule, NowForTests);

        Assert.Equal(2, repository.Saved.Count);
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
