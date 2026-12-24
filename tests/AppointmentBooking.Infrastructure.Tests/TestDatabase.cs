using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AppointmentBooking.Infrastructure.Tests;

// Connects the tests to a real SQL Server test database.
// The connection string comes from this project's user secrets, under ConnectionStrings:Test.
internal static class TestDatabase
{
    public static DbContextOptions<SalonDbContext> Options()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets(typeof(TestDatabase).Assembly)
            .Build();

        // In CI there are no user secrets, so the connection can come from an environment variable instead.
        var connection = config["ConnectionStrings:Test"]
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Test")
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings:Test with dotnet user-secrets in the Infrastructure test project.");

        // Safety check: the tests delete and recreate the database, so they must never point at the development database.
        if (!connection.Contains("Database=AppointmentBooking_Test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The test connection must use the database AppointmentBooking_Test.");
        }

        return new DbContextOptionsBuilder<SalonDbContext>()
            .UseSqlServer(connection)
            .Options;
    }

    // Starts each test from an empty database, with the current migrations applied.
    public static async Task ResetAsync(DbContextOptions<SalonDbContext> options)
    {
        await using var db = new SalonDbContext(options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }
}
