using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure.Tests;

// Tests in the same collection run one after another, because they reset the same test database.
[Collection("Test database")]
public class EfBookingRepositoryTests
{
    private readonly SqlServerFixture _sql;

    public EfBookingRepositoryTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    private static readonly DateTime NowForTests = new DateTime(2026, 12, 20, 9, 0, 0);

    // Two requests reach the database at the same time. Request A checks the time, then request B
    // books it completely, and only then does request A try to save. A must be refused.
    [Fact]
    public async Task A_booking_is_refused_if_another_booking_takes_the_time_after_its_check()
    {
        var options = TestDatabase.Options(_sql);
        await TestDatabase.ResetAsync(options);

        var service = new SalonService("Haircut", TimeSpan.FromMinutes(60));
        var customer = new Customer("Asha Test", "07700 900123");
        await using (var setup = new SalonDbContext(options))
        {
            setup.Services.Add(service);
            setup.Customers.Add(customer);
            await setup.SaveChangesAsync();
        }

        var schedule = SalonSchedule();
        var start = new DateTime(2027, 3, 1, 10, 0, 0); // a Monday

        // Each request has its own database context, as in the real API.
        await using var dbA = new SalonDbContext(options);
        await using var dbB = new SalonDbContext(options);
        var repoA = new EfBookingRepository(dbA);
        var repoB = new EfBookingRepository(dbB);

        // Request A checks first, and finds nothing.
        var bookingA = new Booking(start, service, schedule, NowForTests, customer.Id);
        var overlapsForA = await repoA.FindOverlappingAsync(bookingA.Start, bookingA.End);
        Assert.Empty(overlapsForA);

        // Request B books the same time completely, before A saves.
        await new BookSlot(repoB).ExecuteAsync(service, customer.Id, start, schedule, NowForTests);

        // Request A now tries to save. It must be refused.
        await Assert.ThrowsAsync<SlotTakenException>(() => repoA.SaveBookingAsync(bookingA));

        // Only B's booking is in the database.
        await using var check = new SalonDbContext(options);
        Assert.Single(await check.Bookings.ToListAsync());
    }

    private static WeeklySchedule SalonSchedule()
    {
        var schedule = new WeeklySchedule();
        schedule.SetHours(DayOfWeek.Monday, new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        return schedule;
    }
}
