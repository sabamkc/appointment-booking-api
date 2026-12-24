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

    // Test helper: lets a test check what was saved.
    public IReadOnlyList<Booking> Saved => _bookings;
}
