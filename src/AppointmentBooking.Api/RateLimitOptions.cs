namespace AppointmentBooking.Api;

// How many requests one client (one IP address) may make. The numbers are in appsettings.json, section RateLimits.
public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    // Customer sign-ups per IP address per hour.
    public int CustomerSignUpPerHour { get; set; }

    // Booking requests per IP address per minute. Repeated and refused requests count too.
    public int BookingRequestsPerMinute { get; set; }
}
