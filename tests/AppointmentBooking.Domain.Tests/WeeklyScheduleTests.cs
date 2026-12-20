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

    [Fact]
    public void Closed_day_has_no_slots()
    {
        var schedule = new WeeklySchedule();
        var saturday = new DateTime(2026, 12, 19);

        var slots = schedule.SlotsFor(saturday, TimeSpan.FromMinutes(60));

        Assert.Empty(slots);
    }

    [Fact]
    public void Monday_with_a_one_hour_service_has_slots_every_thirty_minutes_from_nine_to_four()
    {
        var schedule = new WeeklySchedule();
        schedule.SetHours(DayOfWeek.Monday, new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        var monday = new DateTime(2026, 12, 21);

        var slots = schedule.SlotsFor(monday, TimeSpan.FromMinutes(60));

        Assert.Equal(15, slots.Count);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 0, 0), slots.First());
        Assert.Equal(new DateTime(2026, 12, 21, 16, 0, 0), slots.Last());
    }

    [Fact]
    public void Service_longer_than_the_opening_hours_has_no_slots()
    {
        var schedule = new WeeklySchedule();
        schedule.SetHours(DayOfWeek.Monday, new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        var monday = new DateTime(2026, 12, 21);

        var slots = schedule.SlotsFor(monday, TimeSpan.FromHours(9));

        Assert.Empty(slots);
    }
}
