using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppointmentBooking.Api.Tests;

// Starts the real API in memory, pointed at the API test database.
public class SalonApiFactory : WebApplicationFactory<Program>
{
    // The staff key the tests send. It is a test value, not a real secret.
    public const string StaffKey = "test-staff-key";

    private readonly string _connection;

    public SalonApiFactory(string connection)
    {
        _connection = connection;
        RegisterPath = Path.Combine(Path.GetTempPath(), $"salon-register-{Guid.NewGuid():N}.log");
    }

    // The deletion register file for this factory. Each factory gets its own file.
    public string RegisterPath { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connection);
        builder.UseSetting("StaffApiKey", StaffKey);
        builder.UseSetting("DeletionRegister:Path", RegisterPath);
    }
}
