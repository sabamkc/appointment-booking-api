using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppointmentBooking.Api.Tests;

// Starts the real API in memory, pointed at the API test database.
public class SalonApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connection;

    public SalonApiFactory(string connection)
    {
        _connection = connection;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connection);
    }
}
