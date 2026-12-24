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
        catch (DbUpdateException ex) when (IsDuplicateKey(ex))
        {
            // Another request saved the same idempotency key first. The use case turns this into the
            // existing booking, so the client gets the same answer.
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

    public async Task<Booking?> FindByIdempotencyKeyAsync(string key)
    {
        return await _db.Bookings.FirstOrDefaultAsync(b => b.IdempotencyKey == key);
    }

    // SQL Server error 2601 or 2627 means a unique index was broken.
    private static bool IsDuplicateKey(DbUpdateException ex)
    {
        return ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
            && (sql.Number == 2601 || sql.Number == 2627);
    }
}
