using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure.Tests;

// Tests in the same collection run one after another, because they reset the same test database.
[Collection("Test database")]
public class IdempotencyRaceTests
{
    private readonly SqlServerFixture _sql;

    public IdempotencyRaceTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    private static readonly DateTime NowForTests = new DateTime(2026, 12, 20, 9, 0, 0);

    // Two requests with the same key run at the same time. Request A checks the time and pauses.
    // Request B books the time with the same key and finishes. Then A saves. Its save is refused,
    // and it must return B's booking, not a 409.
    [Fact]
    public async Task Two_requests_with_the_same_key_give_one_booking_and_the_same_answer()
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
        var pausingA = new PausingRepository(new EfBookingRepository(dbA));
        var repoB = new EfBookingRepository(dbB);

        // Request A checks the time, then pauses.
        var requestA = new BookSlot(pausingA).ExecuteAsync(service, customer.Id, start, schedule, NowForTests, "same-key");
        await pausingA.Checked;

        // Request B books the same time with the same key, while A is paused.
        var resultB = await new BookSlot(repoB).ExecuteAsync(service, customer.Id, start, schedule, NowForTests, "same-key");

        // A carries on. Its save is refused, and it returns B's booking.
        pausingA.Release();
        var resultA = await requestA;

        Assert.False(resultB.IsReplay);
        Assert.True(resultA.IsReplay);
        Assert.Equal(resultB.Booking.Id, resultA.Booking.Id);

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
