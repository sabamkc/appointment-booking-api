namespace AppointmentBooking.Domain.Tests;

public class BookingTests
{
    private static readonly DateTime NowForTests = new DateTime(2026, 12, 17, 9, 0, 0);
    private static readonly Guid CustomerId = Guid.NewGuid();

    [Fact]
    public void Booking_before_opening_hours_is_refused()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 8, 0, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, NowForTests, CustomerId); });
    }

    [Fact]
    public void Booking_between_opening_hours_is_allowed()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);

        var booking = new Booking(start, service, schedule, NowForTests, CustomerId);

        Assert.Equal(start, booking.Start);
    }

    [Fact]
    public void Booking_ends_when_its_service_ends()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);
        var expectedEnd = new DateTime(2026, 12, 21, 11, 0, 0);

        var booking = new Booking(start, service, schedule, NowForTests, CustomerId);

        Assert.Equal(expectedEnd, booking.End);
    }

    [Fact]
    public void Booking_after_closing_is_refused()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 18, 0, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, NowForTests, CustomerId); });
    }

    [Fact]
    public void Booking_that_ends_after_closing_is_refused()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 16, 30, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, NowForTests, CustomerId); });
    }

    [Fact]
    public void Long_service_running_past_closing_is_refused()
    {
        var schedule = SalonSchedule();
        var service = new SalonService("Colour", TimeSpan.FromMinutes(90));
        var start = new DateTime(2026, 12, 21, 16, 0, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, NowForTests, CustomerId); });
    }

    [Fact]
    public void Booking_ending_exactly_at_closing_is_allowed()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 16, 0, 0);
        var expectedEnd = new DateTime(2026, 12, 21, 17, 0, 0);

        var booking = new Booking(start, service, schedule, NowForTests, CustomerId);

        Assert.Equal(expectedEnd, booking.End);
    }

    [Fact]
    public void Booking_in_the_past_is_refused()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);
        var now = new DateTime(2026, 12, 21, 10, 30, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, now, CustomerId); });
    }

    [Fact]
    public void Booking_in_the_future_is_allowed()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);

        var booking = new Booking(start, service, schedule, NowForTests, CustomerId);

        Assert.Equal(start, booking.Start);
    }

    [Fact]
    public void Booking_starting_exactly_now_is_refused()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 21, 10, 0, 0);
        var now = new DateTime(2026, 12, 21, 10, 0, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, now, CustomerId); });
    }

    [Fact]
    public void Booking_on_saturday_is_refused_because_salon_is_closed()
    {
        var schedule = SalonSchedule();
        var service = OneHourService();
        var start = new DateTime(2026, 12, 19, 10, 0, 0);

        Assert.Throws<ArgumentException>(() => { new Booking(start, service, schedule, NowForTests, CustomerId); });
    }

    [Fact]
    public void Cancelled_before_cutoff_is_allowed()
    {
        var booking = MondayBooking();
        var cancel = new DateTime(2026, 12, 21, 13, 0, 0);

        Assert.True(booking.CanBeCancelled(cancel));
    }

    [Fact]
    public void Cancelled_exactly_at_cutoff_is_allowed()
    {
        var booking = MondayBooking();
        var cancel = new DateTime(2026, 12, 21, 14, 0, 0);

        Assert.True(booking.CanBeCancelled(cancel));
    }

    [Fact]
    public void Cancelled_too_late_before_start_is_refused()
    {
        var booking = MondayBooking();
        var cancel = new DateTime(2026, 12, 21, 15, 0, 0);

        Assert.False(booking.CanBeCancelled(cancel));
    }

    [Fact]
    public void Cancelled_after_start_is_refused()
    {
        var booking = MondayBooking();
        var cancel = new DateTime(2026, 12, 21, 16, 30, 0);

        Assert.False(booking.CanBeCancelled(cancel));
    }

    [Fact]
    public void Cancel_before_cutoff_marks_the_booking_as_cancelled()
    {
        var booking = MondayBooking();

        booking.Cancel(new DateTime(2026, 12, 21, 13, 0, 0));

        Assert.True(booking.IsCancelled);
    }

    [Fact]
    public void Cancel_too_late_is_refused_and_the_booking_stays_active()
    {
        var booking = MondayBooking();
        var cancel = new DateTime(2026, 12, 21, 15, 0, 0);

        Assert.Throws<ArgumentException>(() => { booking.Cancel(cancel); });
        Assert.False(booking.IsCancelled);
    }

    [Fact]
    public void Cancelling_twice_is_refused()
    {
        var booking = MondayBooking();
        booking.Cancel(new DateTime(2026, 12, 21, 13, 0, 0));

        Assert.Throws<ArgumentException>(() => { booking.Cancel(new DateTime(2026, 12, 21, 13, 0, 0)); });
    }

    [Fact]
    public void Booking_overlaps_a_time_that_shares_part_of_its_hours()
    {
        var booking = MondayBooking();

        Assert.True(booking.Overlaps(new DateTime(2026, 12, 21, 16, 30, 0), new DateTime(2026, 12, 21, 17, 30, 0)));
        Assert.False(booking.Overlaps(new DateTime(2026, 12, 21, 15, 0, 0), new DateTime(2026, 12, 21, 16, 0, 0)));
        Assert.False(booking.Overlaps(new DateTime(2026, 12, 21, 17, 0, 0), new DateTime(2026, 12, 21, 18, 0, 0)));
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

    private static Booking MondayBooking()
    {
        var start = new DateTime(2026, 12, 21, 16, 0, 0);
        return new Booking(start, OneHourService(), SalonSchedule(), NowForTests, CustomerId);
    }
}
