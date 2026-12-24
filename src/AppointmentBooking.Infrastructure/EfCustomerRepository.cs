using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure;

// Customer data, and the deletion of personal data.
public class EfCustomerRepository : ICustomerRepository
{
    private readonly SalonDbContext _db;

    // The chair as it was read at the start of this deletion.
    private Chair? _chair;

    public EfCustomerRepository(SalonDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Customer customer)
    {
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
    }

    public async Task<Customer?> GetAsync(Guid id)
    {
        return await _db.Customers.FindAsync(id);
    }

    public async Task<List<Booking>> FindUpcomingBookingsAsync(Guid customerId, DateTime now)
    {
        // Read the chair first. A booking saved after this point changes the chair, so the save
        // in SaveDeletionAsync fails instead of clearing a customer who has just booked.
        _chair = await _db.Chairs.SingleAsync();

        return await _db.Bookings
            .Where(b => b.CustomerId == customerId && !b.IsCancelled && b.End > now)
            .OrderBy(b => b.Start)
            .ToListAsync();
    }

    public async Task SaveDeletionAsync(Customer customer)
    {
        if (_chair is null)
        {
            throw new InvalidOperationException(
                "Call FindUpcomingBookingsAsync before SaveDeletionAsync, in the same request.");
        }

        _db.Customers.Update(customer);

        // The customer change and the chair change are saved together, or neither is.
        _chair.BookingCount++;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // A booking was saved after this deletion read the chair. The caller can try again,
            // and then the upcoming booking will block the deletion.
            throw new ConcurrentChangeException();
        }
    }
}
