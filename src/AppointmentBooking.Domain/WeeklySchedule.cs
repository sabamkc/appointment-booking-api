namespace AppointmentBooking.Domain;

public class WeeklySchedule
{
    private readonly Dictionary<DayOfWeek, OpeningHours> _days = new();

    public void SetHours(DayOfWeek day, OpeningHours hours)
    {
        _days[day] = hours;
    }

    public OpeningHours? HoursFor(DayOfWeek day)
    {
        return _days.TryGetValue(day, out var hours) ? hours : null;
    }

    // Start times every 30 minutes, for a service of the given length.
    // A slot is offered only if the service finishes before the salon closes.
    public List<DateTime> SlotsFor(DateTime date, TimeSpan duration)
    {
        var slots = new List<DateTime>();

        var hours = HoursFor(date.DayOfWeek);
        if (hours is null)
        {
            return slots;
        }

        var dayStart = date.Date + hours.Open.ToTimeSpan();
        var lastStart = date.Date + hours.Close.ToTimeSpan() - duration;

        for (var slot = dayStart; slot <= lastStart; slot = slot.AddMinutes(30))
        {
            slots.Add(slot);
        }

        return slots;
    }
}
