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

    public async Task<BookingResult> ExecuteAsync(
        SalonService service,
        Guid customerId,
        DateTime start,
        WeeklySchedule schedule,
        DateTime now,
        string? idempotencyKey = null)
    {
        // 0. A key that already made a booking gives back that booking. Nothing new is booked.
        if (idempotencyKey is not null)
        {
            var existing = await _repository.FindByIdempotencyKeyAsync(idempotencyKey);
            if (existing is not null)
            {
                return ReplayOrReject(existing, service, start);
            }
        }

        // 1. Build the booking. The Booking class checks the rules and throws
        //    ArgumentException if one is broken. Nothing is saved yet.
        var booking = new Booking(start, service, schedule, now, customerId, idempotencyKey);

        try
        {
            // 2. Ask the repository for active bookings that overlap the new one.
            //    If there are any, the time is taken.
            var overlapping = await _repository.FindOverlappingAsync(booking.Start, booking.End);
            if (overlapping.Count > 0)
            {
                throw new SlotTakenException("Another booking overlaps this time.");
            }

            // 3. Save. The repository refuses the save if the customer has no personal details,
            //    or if another change to the salon was saved after step 2 read it (Stage 4).
            await _repository.SaveBookingAsync(booking);
            return new BookingResult(booking, IsReplay: false);
        }
        catch (SlotTakenException)
        {
            // A request with the same key may have saved just before this one.
            // If so, that booking is the answer, not a 409.
            if (idempotencyKey is null)
            {
                throw;
            }

            var raced = await _repository.FindByIdempotencyKeyAsync(idempotencyKey);
            if (raced is null)
            {
                throw;
            }

            return ReplayOrReject(raced, service, start);
        }
    }

    // The same key for the same service and time is a replay. The same key for another
    // service or time means the client reused a key, so it is refused.
    private static BookingResult ReplayOrReject(Booking existing, SalonService service, DateTime start)
    {
        if (existing.ServiceId != service.Id || existing.Start != start)
        {
            throw new IdempotencyKeyReusedException(
                "This Idempotency-Key was already used for a different booking.");
        }

        return new BookingResult(existing, IsReplay: true);
    }
}
