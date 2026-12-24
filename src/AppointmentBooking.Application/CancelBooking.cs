using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

// The use case: "a customer cancels their booking, if it is not too late".
public class CancelBooking
{
    private readonly IBookingRepository _repository;

    public CancelBooking(IBookingRepository repository)
    {
        _repository = repository;
    }

    // Throws ArgumentException if the cancellation rules refuse it.
    public async Task<Booking> ExecuteAsync(Guid bookingId, Guid customerId, DateTime now)
    {
        var booking = await _repository.GetBookingAsync(bookingId);

        // A booking that belongs to someone else is reported as not found, so ids cannot be probed.
        if (booking is null || booking.CustomerId != customerId)
        {
            throw new BookingNotFoundException(bookingId);
        }

        booking.Cancel(now);
        await _repository.SaveChangesAsync();
        return booking;
    }
}
