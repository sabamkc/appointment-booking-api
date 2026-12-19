namespace AppointmentBooking.Domain.Tests;

public class WeeklyScheduleTests
{
    [Fact]
    public void Empty_schedule_has_no_hours_for_saturday()
    {
        var schedule = new WeeklySchedule();

        var hours = schedule.HoursFor(DayOfWeek.Saturday);

        Assert.Null(hours);
    }

    [Fact]
    public void Schedule_returns_the_hours_set_for_monday()
    {
        var schedule = new WeeklySchedule();
        var monday = new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0));
        schedule.SetHours(DayOfWeek.Monday, monday);

        var hours = schedule.HoursFor(DayOfWeek.Monday);

        Assert.Equal(monday, hours);
    }
}
