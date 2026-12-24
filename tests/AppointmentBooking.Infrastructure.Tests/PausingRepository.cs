using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Infrastructure.Tests;

// Wraps a real repository. After the overlap check it pauses until the test releases it,
// so the test can run another request in the middle.
internal class PausingRepository : IBookingRepository
{
    private readonly IBookingRepository _inner;
    private readonly TaskCompletionSource _checked = new();
    private readonly TaskCompletionSource _release = new();

    public PausingRepository(IBookingRepository inner)
    {
        _inner = inner;
    }

    // Completes when the overlap check has run, and the request is paused.
    public Task Checked => _checked.Task;

    public void Release() => _release.SetResult();

    public Task<Booking?> FindByIdempotencyKeyAsync(string key) => _inner.FindByIdempotencyKeyAsync(key);

    public async Task<List<Booking>> FindOverlappingAsync(DateTime start, DateTime end)
    {
        var overlapping = await _inner.FindOverlappingAsync(start, end);
        _checked.SetResult();
        await _release.Task;
        return overlapping;
    }

    public Task SaveBookingAsync(Booking booking) => _inner.SaveBookingAsync(booking);

    public Task<List<Booking>> FindBookingsOnDayAsync(DateTime dayStart, DateTime dayEnd) =>
        _inner.FindBookingsOnDayAsync(dayStart, dayEnd);

    public Task<Booking?> GetBookingAsync(Guid id) => _inner.GetBookingAsync(id);

    public Task SaveChangesAsync() => _inner.SaveChangesAsync();
}
