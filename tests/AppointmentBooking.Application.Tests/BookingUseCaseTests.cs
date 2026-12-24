using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Application.Tests;

public class BookingUseCaseTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 20, 9, 0, 0);
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly SalonService Haircut = new SalonService("Haircut", TimeSpan.FromMinutes(60));

    [Fact]
    public async Task Free_slots_leave_out_the_times_a_booking_takes()
    {
        var bookings = new FakeBookingRepository();
        await new BookSlot(bookings).ExecuteAsync(Haircut, CustomerId, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now);

        var slots = await new GetFreeSlots(bookings).ExecuteAsync(Haircut, new DateTime(2026, 12, 21), SalonSchedule());

        Assert.Contains(new DateTime(2026, 12, 21, 9, 0, 0), slots);
        Assert.Contains(new DateTime(2026, 12, 21, 11, 0, 0), slots);
        Assert.DoesNotContain(new DateTime(2026, 12, 21, 9, 30, 0), slots);
        Assert.DoesNotContain(new DateTime(2026, 12, 21, 10, 0, 0), slots);
        Assert.DoesNotContain(new DateTime(2026, 12, 21, 10, 30, 0), slots);
    }

    [Fact]
    public async Task A_closed_day_has_no_free_slots()
    {
        // 26 December 2026 is a Saturday, and the schedule is open on weekdays only.
        var slots = await new GetFreeSlots(new FakeBookingRepository())
            .ExecuteAsync(Haircut, new DateTime(2026, 12, 26), SalonSchedule());

        Assert.Empty(slots);
    }

    [Fact]
    public async Task A_customer_can_cancel_their_own_booking()
    {
        var bookings = new FakeBookingRepository();
        var booking = (await new BookSlot(bookings).ExecuteAsync(Haircut, CustomerId, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now)).Booking;

        var cancelled = await new CancelBooking(bookings).ExecuteAsync(booking.Id, CustomerId, Now);

        Assert.True(cancelled.IsCancelled);
    }

    [Fact]
    public async Task Another_customers_booking_is_reported_as_not_found_and_stays_active()
    {
        var bookings = new FakeBookingRepository();
        var booking = (await new BookSlot(bookings).ExecuteAsync(Haircut, CustomerId, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now)).Booking;

        await Assert.ThrowsAsync<BookingNotFoundException>(() =>
            new CancelBooking(bookings).ExecuteAsync(booking.Id, Guid.NewGuid(), Now));

        Assert.False(booking.IsCancelled);
    }

    [Fact]
    public async Task A_late_cancellation_is_refused()
    {
        var bookings = new FakeBookingRepository();
        var booking = (await new BookSlot(bookings).ExecuteAsync(Haircut, CustomerId, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now)).Booking;

        // Thirty minutes before the start is inside the two-hour cutoff.
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new CancelBooking(bookings).ExecuteAsync(booking.Id, CustomerId, new DateTime(2026, 12, 21, 9, 30, 0)));

        Assert.False(booking.IsCancelled);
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
}
