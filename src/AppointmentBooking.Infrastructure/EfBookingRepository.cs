using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure;

// The real adapter: it does the same job as FakeBookingRepository, but with SQL Server.
public class EfBookingRepository : IBookingRepository
{
    private readonly SalonDbContext _db;

    // The chair as it was read at the start of this request.
    private Chair? _chair;

    public EfBookingRepository(SalonDbContext db)
    {
        _db = db;
    }

    public async Task SaveBookingAsync(Booking booking)
    {
        if (_chair is null)
        {
            throw new InvalidOperationException(
                "Call FindOverlappingAsync before SaveBookingAsync, in the same request.");
        }

        _db.Bookings.Add(booking);
        _chair.BookingCount++;

        try
        {
            // One save: the new booking and the chair change together, or neither happens.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another booking changed the chair after this request read it, so this booking is refused.
            throw new SlotTakenException("Another booking took this time.");
        }
    }

    public async Task<List<Booking>> FindOverlappingAsync(DateTime start, DateTime end)
    {
        // Read the chair before the overlap check. If it were read after, a booking saved in
        // between would be missed.
        _chair = await _db.Chairs.SingleAsync();

        // The filter runs in SQL, because it comes before ToListAsync.
        // The overlap test is the same as Booking.Overlaps.
        return await _db.Bookings
            .Where(b => !b.IsCancelled && b.Start < end && start < b.End)
            .ToListAsync();
    }
}
