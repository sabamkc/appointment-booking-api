using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Infrastructure.Tests;

// Wraps a real customer repository. After the upcoming-booking check it pauses until the test releases it,
// so the test can run a booking in the middle of a deletion.
internal class PausingCustomerRepository : ICustomerRepository
{
    private readonly ICustomerRepository _inner;
    private readonly TaskCompletionSource _checked = new();
    private readonly TaskCompletionSource _release = new();

    public PausingCustomerRepository(ICustomerRepository inner)
    {
        _inner = inner;
    }

    // Completes when the upcoming-booking check has run, and the deletion is paused.
    public Task Checked => _checked.Task;

    public void Release() => _release.SetResult();

    public Task AddAsync(Customer customer) => _inner.AddAsync(customer);

    public Task<Customer?> GetAsync(Guid id) => _inner.GetAsync(id);

    public async Task<List<Booking>> FindUpcomingBookingsAsync(Guid customerId, DateTime now)
    {
        var upcoming = await _inner.FindUpcomingBookingsAsync(customerId, now);
        _checked.SetResult();
        await _release.Task;
        return upcoming;
    }

    public Task SaveDeletionAsync(Customer customer) => _inner.SaveDeletionAsync(customer);
}
