using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

// Customer data and the deletion of personal data. Both use the same database as bookings.
public interface ICustomerRepository
{
    public Task AddAsync(Customer customer);

    // Returns the customer even if their personal data was deleted. Returns null if there is no such customer.
    public Task<Customer?> GetAsync(Guid id);

    // Bookings for this customer that have not ended yet, earliest first. Reads the chair row first.
    public Task<List<Booking>> FindUpcomingBookingsAsync(Guid customerId, DateTime now);

    // Saves the cleared customer, and changes the chair row so no booking can be saved at the same time.
    // Must be called after FindUpcomingBookingsAsync in the same request.
    public Task SaveDeletionAsync(Customer customer);
}
