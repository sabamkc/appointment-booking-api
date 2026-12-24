using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Api.Tests;

// The API tests use their own database, AppointmentBooking_ApiTest, so they never reset the
// database that the Infrastructure tests use. SqlServerFixture starts the SQL Server container.
internal static class ApiTestDatabase
{
    public const string Name = "AppointmentBooking_ApiTest";

    public static string ConnectionString(SqlServerFixture sql) => sql.ConnectionString(Name);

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
