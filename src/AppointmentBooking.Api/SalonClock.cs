namespace AppointmentBooking.Api;

public static class SalonClock
{
    // The current time in the salon's time zone (Europe/London), not the computer's own clock.
    public static DateTime Now(TimeZoneInfo zone)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
    }
}
