using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Application.Tests;

// A stand-in for the real database. It keeps bookings in a list in memory,
// so tests need no SQL Server.
public class FakeBookingRepository : IBookingRepository
{
    private readonly List<Booking> _bookings = new();

    public Task SaveBookingAsync(Booking booking)
    {
        _bookings.Add(booking);
        return Task.CompletedTask;
    }

    public Task<List<Booking>> FindOverlappingAsync(DateTime start, DateTime end)
    {
        var overlapping = _bookings
            .Where(b => !b.IsCancelled && b.Overlaps(start, end))
            .ToList();

        return Task.FromResult(overlapping);
    }

    public Task<Booking?> FindByIdempotencyKeyAsync(string key)
    {
        var booking = _bookings.FirstOrDefault(b => b.IdempotencyKey == key);
        return Task.FromResult(booking);
    }

    public Task<List<Booking>> FindBookingsOnDayAsync(DateTime dayStart, DateTime dayEnd)
    {
        var onDay = _bookings
            .Where(b => !b.IsCancelled && b.Start >= dayStart && b.Start < dayEnd)
            .ToList();

        return Task.FromResult(onDay);
    }

    public Task<Booking?> GetBookingAsync(Guid id)
    {
        return Task.FromResult(_bookings.FirstOrDefault(b => b.Id == id));
    }

    // Nothing to save: the fake keeps the same objects that the tests hold.
    public Task SaveChangesAsync()
    {
        return Task.CompletedTask;
    }

    // Test helper: lets a test check what was saved.
    public IReadOnlyList<Booking> Saved => _bookings;
}
