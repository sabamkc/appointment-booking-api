using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure.Tests;

// Connects the tests to the test database on the SQL Server container that SqlServerFixture starts.
internal static class TestDatabase
{
    public const string Name = "AppointmentBooking_Test";

    public static DbContextOptions<SalonDbContext> Options(SqlServerFixture sql)
    {
        return new DbContextOptionsBuilder<SalonDbContext>()
            .UseSqlServer(sql.ConnectionString(Name))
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
