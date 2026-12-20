namespace AppointmentBooking.Api;

// The shape of the "SalonHours" section in appsettings.json.
public class SalonHoursOptions
{
    public Dictionary<DayOfWeek, DayHoursOptions> Days { get; set; } = new();
}

public class DayHoursOptions
{
    public string Open { get; set; } = "";

    public string Close { get; set; } = "";
}
