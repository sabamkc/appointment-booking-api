using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

// The use case: "a customer books a time".
// The repository is the only thing it holds. Everything else comes in per call.
public class BookSlot
{
    private readonly IBookingRepository _repository;

    public BookSlot(IBookingRepository repository)
    {
        _repository = repository;
    }

    public async Task<Booking> ExecuteAsync(SalonService service, DateTime start, WeeklySchedule schedule, DateTime now)
    {
        // 1. Build the booking. The Booking class checks the rules and throws
        //    ArgumentException if one is broken. Nothing is saved yet.
        var booking = new Booking(start, service, schedule, now);

        // 2. Ask the repository for active bookings that overlap the new one.
        //    If there are any, the time is taken.
        var overlapping = await _repository.FindOverlappingAsync(booking.Start, booking.End);
        if (overlapping.Count > 0)
        {
            throw new SlotTakenException("Another booking overlaps this time.");
        }

        // 3. Save and return the booking.
        //    Not safe if two requests run at the same time: both can pass step 2.
        //    This is fixed in Stage 4.
        await _repository.SaveBookingAsync(booking);
        return booking;
    }
}
