using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure;

// The real adapter: it does the same job as FakeBookingRepository, but with SQL Server.
public class EfBookingRepository : IBookingRepository
{
    private readonly SalonDbContext _db;

    public EfBookingRepository(SalonDbContext db)
    {
        _db = db;
    }

    public async Task SaveBookingAsync(Booking booking)
    {
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();
    }

    public async Task<List<Booking>> FindOverlappingAsync(DateTime start, DateTime end)
    {
        // The filter runs in SQL, because it comes before ToListAsync.
        // The overlap test is the same as Booking.Overlaps.
        return await _db.Bookings
            .Where(b => !b.IsCancelled && b.Start < end && start < b.End)
            .ToListAsync();
    }
}
