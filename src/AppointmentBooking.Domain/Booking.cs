namespace AppointmentBooking.Domain;

public class Booking
{
    public Booking(DateTime start, Service service, WeeklySchedule schedule, DateTime now)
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

        Start = start;
        End = end;
    }

    public DateTime Start { get; }

    public DateTime End { get; }

    public bool CanBeCancelled(DateTime cancellationTime)
    {
        var cutOffTime = TimeSpan.FromHours(2);
        var timeLeft = Start - cancellationTime;
        return timeLeft >= cutOffTime;
    }
}
