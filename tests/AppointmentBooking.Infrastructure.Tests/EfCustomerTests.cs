using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure.Tests;

// Tests in the same collection run one after another, because they reset the same test database.
[Collection("Test database")]
public class EfCustomerTests
{
    private readonly SqlServerFixture _sql;

    public EfCustomerTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    private static readonly DateTime NowForTests = new DateTime(2026, 12, 20, 9, 0, 0);
    private static readonly DateTime Monday = new DateTime(2027, 3, 1, 10, 0, 0);

    [Fact]
    public async Task Deleting_personal_data_clears_the_name_and_phone_and_is_recorded()
    {
        var options = TestDatabase.Options(_sql);
        var (_, customer) = await SeedAsync(options);
        var register = new MemoryRegister();

        await using (var db = new SalonDbContext(options))
        {
            var deleted = await new DeleteCustomerPersonalData(new EfCustomerRepository(db), register)
                .ExecuteAsync(customer.Id, NowForTests);
            Assert.True(deleted);
        }

        await using var check = new SalonDbContext(options);
        var stored = await check.Customers.FindAsync(customer.Id);
        Assert.NotNull(stored);
        Assert.Null(stored!.Name);
        Assert.Null(stored.Phone);
        Assert.NotNull(stored.DeletedAt);
        Assert.Equal(new[] { customer.Id }, register.Entries);
    }

    [Fact]
    public async Task Deletion_is_refused_while_a_booking_has_not_ended()
    {
        var options = TestDatabase.Options(_sql);
        var (service, customer) = await SeedAsync(options);
        await BookAsync(options, service, customer.Id);
        var register = new MemoryRegister();

        await using (var db = new SalonDbContext(options))
        {
            await Assert.ThrowsAsync<CustomerHasUpcomingBookingsException>(() =>
                new DeleteCustomerPersonalData(new EfCustomerRepository(db), register)
                    .ExecuteAsync(customer.Id, NowForTests));
        }

        Assert.Empty(register.Entries);
        await using var check = new SalonDbContext(options);
        Assert.NotNull((await check.Customers.FindAsync(customer.Id))!.Name);
    }

    [Fact]
    public async Task A_customer_whose_details_were_deleted_cannot_book()
    {
        var options = TestDatabase.Options(_sql);
        var (service, customer) = await SeedAsync(options);
        await DeleteAsync(options, customer.Id);

        await using (var db = new SalonDbContext(options))
        {
            await Assert.ThrowsAsync<CustomerNotFoundException>(() =>
                new BookSlot(new EfBookingRepository(db))
                    .ExecuteAsync(service, customer.Id, Monday, SalonSchedule(), NowForTests));
        }

        await using var check = new SalonDbContext(options);
        Assert.Empty(await check.Bookings.ToListAsync());
    }

    // A booking is saved while a deletion is paused after its upcoming-booking check.
    // The deletion must then fail, and the customer keeps their details.
    [Fact]
    public async Task A_deletion_fails_if_a_booking_is_saved_while_the_deletion_is_checking()
    {
        var options = TestDatabase.Options(_sql);
        var (service, customer) = await SeedAsync(options);
        var register = new MemoryRegister();

        await using var dbDeletion = new SalonDbContext(options);
        var pausing = new PausingCustomerRepository(new EfCustomerRepository(dbDeletion));
        var deletion = new DeleteCustomerPersonalData(pausing, register).ExecuteAsync(customer.Id, NowForTests);
        await pausing.Checked;

        await BookAsync(options, service, customer.Id);

        pausing.Release();
        await Assert.ThrowsAsync<ConcurrentChangeException>(() => deletion);

        await using var check = new SalonDbContext(options);
        Assert.NotNull((await check.Customers.FindAsync(customer.Id))!.Name);
        Assert.Single(await check.Bookings.ToListAsync());

        // The register holds the id even though the deletion failed. That is the designed trade-off:
        // a later restore clears the customer, whose deletion was already requested.
        Assert.Single(register.Entries);
    }

    private static async Task<(SalonService Service, Customer Customer)> SeedAsync(DbContextOptions<SalonDbContext> options)
    {
        await TestDatabase.ResetAsync(options);

        var service = new SalonService("Haircut", TimeSpan.FromMinutes(60));
        var customer = new Customer("Asha Test", "07700 900123");
        await using var db = new SalonDbContext(options);
        db.Services.Add(service);
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return (service, customer);
    }

    private static async Task BookAsync(DbContextOptions<SalonDbContext> options, SalonService service, Guid customerId)
    {
        await using var db = new SalonDbContext(options);
        await new BookSlot(new EfBookingRepository(db))
            .ExecuteAsync(service, customerId, Monday, SalonSchedule(), NowForTests);
    }

    private static async Task DeleteAsync(DbContextOptions<SalonDbContext> options, Guid customerId)
    {
        await using var db = new SalonDbContext(options);
        await new DeleteCustomerPersonalData(new EfCustomerRepository(db), new MemoryRegister())
            .ExecuteAsync(customerId, NowForTests);
    }

    private static WeeklySchedule SalonSchedule()
    {
        var schedule = new WeeklySchedule();
        schedule.SetHours(DayOfWeek.Monday, new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        return schedule;
    }

    // Keeps the ids in memory, in place of the register file.
    private class MemoryRegister : IDeletionRegister
    {
        private readonly List<Guid> _ids = new();

        public Task RecordAsync(Guid customerId, DateTime deletedAt)
        {
            _ids.Add(customerId);
            return Task.CompletedTask;
        }

        public IReadOnlyList<Guid> Entries => _ids;
    }
}
