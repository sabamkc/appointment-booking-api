using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

public interface IBookingRepository
{
    public Task SaveBookingAsync(Booking booking);
    public Task<List<Booking>> FindOverlappingAsync(DateTime start, DateTime end);
    public Task<Booking?> FindByIdempotencyKeyAsync(string key);

    // Active bookings that start on this day, for the free-slot search.
    public Task<List<Booking>> FindBookingsOnDayAsync(DateTime dayStart, DateTime dayEnd);

    public Task<Booking?> GetBookingAsync(Guid id);

    // Saves changes that were made to a booking that was already loaded, such as a cancellation.
    public Task SaveChangesAsync();
}
