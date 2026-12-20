namespace AppointmentBooking.Application;

// Thrown when another active booking already overlaps the requested time.
public class SlotTakenException : Exception
{
    public SlotTakenException(string message) : base(message)
    {
    }
}
