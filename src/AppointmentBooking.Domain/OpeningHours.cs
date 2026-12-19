namespace AppointmentBooking.Domain;

public class OpeningHours
{
    public OpeningHours(TimeOnly open, TimeOnly close)
    {
        if (close <= open)
        {
            throw new ArgumentException("Closing time must be after opening time.");
        }

        Open = open;
        Close = close;
    }

    public TimeOnly Open { get; }

    public TimeOnly Close { get; }

    public bool Covers(DateTime start, DateTime end)
    {
        return start.Date == end.Date
            && TimeOnly.FromDateTime(start) >= Open
            && TimeOnly.FromDateTime(end) <= Close;
    }
}
