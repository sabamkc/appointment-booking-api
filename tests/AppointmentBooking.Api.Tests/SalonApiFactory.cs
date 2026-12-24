using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace AppointmentBooking.Api.Tests;

// Starts the real API in memory, pointed at the API test database.
public class SalonApiFactory : WebApplicationFactory<Program>
{
    // The staff key the tests send. It is a test value, not a real secret.
    public const string StaffKey = "test-staff-key";

    // Tests that are not about rate limits use a limit so high that they never reach it.
    private const int HighLimit = 1000;

    private readonly string _connection;
    private readonly int _signUpPerHour;
    private readonly int _bookingsPerMinute;

    public SalonApiFactory(string connection, int signUpPerHour = HighLimit, int bookingsPerMinute = HighLimit)
    {
        _connection = connection;
        _signUpPerHour = signUpPerHour;
        _bookingsPerMinute = bookingsPerMinute;
        RegisterPath = Path.Combine(Path.GetTempPath(), $"salon-register-{Guid.NewGuid():N}.log");
    }

    // The deletion register file for this factory. Each factory gets its own file.
    public string RegisterPath { get; }

    // Every log message the API writes while this factory is running.
    public LogCapture Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connection);
        builder.UseSetting("StaffApiKey", StaffKey);
        builder.UseSetting("DeletionRegister:Path", RegisterPath);
        builder.UseSetting("RateLimits:CustomerSignUpPerHour", _signUpPerHour.ToString());
        builder.UseSetting("RateLimits:BookingRequestsPerMinute", _bookingsPerMinute.ToString());
        builder.ConfigureLogging(logging => logging.AddProvider(Logs));
    }
}
