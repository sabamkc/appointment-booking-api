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
}
