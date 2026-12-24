using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Application.Tests;

// A stand-in for the customer part of the database. It reads bookings from the fake booking repository.
public class FakeCustomerRepository : ICustomerRepository
{
    private readonly FakeBookingRepository _bookings;
    private readonly List<Customer> _customers = new();

    public FakeCustomerRepository(FakeBookingRepository bookings)
    {
        _bookings = bookings;
    }

    // Test helper: lets a test check which customers were saved.
    public IReadOnlyList<Customer> Customers => _customers;

    public Task AddAsync(Customer customer)
    {
        _customers.Add(customer);
        return Task.CompletedTask;
    }

    public Task<Customer?> GetAsync(Guid id)
    {
        return Task.FromResult(_customers.FirstOrDefault(c => c.Id == id));
    }

    public Task<List<Booking>> FindUpcomingBookingsAsync(Guid customerId, DateTime now)
    {
        var upcoming = _bookings.Saved
            .Where(b => b.CustomerId == customerId && !b.IsCancelled && b.End > now)
            .OrderBy(b => b.Start)
            .ToList();

        return Task.FromResult(upcoming);
    }

    public Task SaveDeletionAsync(Customer customer)
    {
        return Task.CompletedTask;
    }
}
