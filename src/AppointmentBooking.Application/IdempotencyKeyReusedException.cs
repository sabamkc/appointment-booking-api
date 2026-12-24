namespace AppointmentBooking.Application;

// Thrown when an idempotency key that already made one booking is sent with a different service or time.
public class IdempotencyKeyReusedException : Exception
{
    public IdempotencyKeyReusedException(string message) : base(message)
    {
    }
}
