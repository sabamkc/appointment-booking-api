using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AppointmentBooking.Api.Tests;

// The API tests use their own database, AppointmentBooking_ApiTest, so they never reset the
// database that the Infrastructure tests use. The connection comes from the same user secrets.
internal static class ApiTestDatabase
{
    private const string RequiredDatabase = "Database=AppointmentBooking_ApiTest";

    public static string ConnectionString()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets(typeof(ApiTestDatabase).Assembly)
            .Build();

        // In CI there are no user secrets, so the connection can come from an environment variable instead.
        var testConnection = config["ConnectionStrings:Test"]
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Test")
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings:Test with dotnet user-secrets (see the Infrastructure test project).");

        var connection = testConnection.Replace(
            "Database=AppointmentBooking_Test", RequiredDatabase, StringComparison.OrdinalIgnoreCase);

        // Safety check: the tests delete and recreate this database, so it must be the API test database.
        if (!connection.Contains(RequiredDatabase, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The test connection must use the database AppointmentBooking_Test, which becomes AppointmentBooking_ApiTest.");
        }

        return connection;
    }

    public static SalonDbContext CreateContext(string connection)
    {
        var options = new DbContextOptionsBuilder<SalonDbContext>().UseSqlServer(connection).Options;
        return new SalonDbContext(options);
    }

    // Starts each test from an empty database with the current migrations, and one service.
    // Returns the id of that service.
    public static async Task<Guid> ResetAsync(string connection)
    {
        await using var db = CreateContext(connection);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        var service = new SalonService("Haircut", TimeSpan.FromMinutes(60));
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return service.Id;
    }
}
