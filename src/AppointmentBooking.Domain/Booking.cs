namespace AppointmentBooking.Domain;

public class Booking
{
    // Used only when the database loads a booking.
    private Booking()
    {
    }

    public Booking(DateTime start, SalonService service, WeeklySchedule schedule, DateTime now, Guid customerId, string? idempotencyKey = null)
    {
        if (start <= now)
        {
            throw new ArgumentException("A booking must start in the future.");
        }

        var end = start + service.Duration;

        var hours = schedule.HoursFor(start.DayOfWeek);
        if (hours is null)
        {
            throw new ArgumentException("The salon is closed on that day.");
        }

        if (!hours.Covers(start, end))
        {
            throw new ArgumentException("A booking must fit inside opening hours.");
        }

        Id = Guid.NewGuid();
        ServiceId = service.Id;
        CustomerId = customerId;
        Start = start;
        End = end;
        IsCancelled = false;
        IdempotencyKey = idempotencyKey;
    }

    public Guid Id { get; private set; }

    public Guid ServiceId { get; private set; }

    // The customer who made the booking. Their name and phone are kept on the Customer row.
    public Guid CustomerId { get; private set; }

    public DateTime Start { get; private set; }

    public DateTime End { get; private set; }

    public bool IsCancelled { get; private set; }

    // The key the client sent with the request, if any. A repeated request with the same key gets the same booking.
    public string? IdempotencyKey { get; private set; }

    public bool CanBeCancelled(DateTime cancellationTime)
    {
        var cutOffTime = TimeSpan.FromHours(2);
        var timeLeft = Start - cancellationTime;
        return timeLeft >= cutOffTime;
    }

    public void Cancel(DateTime cancellationTime)
    {
        if (IsCancelled)
        {
            throw new ArgumentException("This booking is already cancelled.");
        }

        if (!CanBeCancelled(cancellationTime))
        {
            throw new ArgumentException("It is too late to cancel. Cancellation closes 2 hours before the start.");
        }

        IsCancelled = true;
    }

    // True if this booking and the given time range share any time.
    public bool Overlaps(DateTime start, DateTime end)
    {
        return start < End && Start < end;
    }
}
