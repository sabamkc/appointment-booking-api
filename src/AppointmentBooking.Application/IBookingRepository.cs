using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

public interface IBookingRepository
{
    public Task SaveBookingAsync(Booking booking);
    public Task<List<Booking>> FindOverlappingAsync(DateTime start, DateTime end);
    public Task<Booking?> FindByIdempotencyKeyAsync(string key);
}
