using AppointmentBooking.Domain;

namespace AppointmentBooking.Api;

public static class ScheduleFactory
{
    // Turns the settings into a WeeklySchedule.
    // A day that is not in the settings has no entry, so it is closed.
    public static WeeklySchedule From(SalonHoursOptions options)
    {
        var schedule = new WeeklySchedule();

        foreach (var (day, hours) in options.Days)
        {
            var open = TimeOnly.Parse(hours.Open);
            var close = TimeOnly.Parse(hours.Close);
            schedule.SetHours(day, new OpeningHours(open, close));
        }

        return schedule;
    }
}
