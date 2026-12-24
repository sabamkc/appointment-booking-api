using AppointmentBooking.Application;
using AppointmentBooking.Domain;

namespace AppointmentBooking.Application.Tests;

public class CustomerUseCaseTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 20, 9, 0, 0);
    private static readonly SalonService Haircut = new SalonService("Haircut", TimeSpan.FromMinutes(60));

    [Fact]
    public async Task Registering_a_customer_saves_them()
    {
        var customers = new FakeCustomerRepository(new FakeBookingRepository());

        var customer = await new RegisterCustomer(customers).ExecuteAsync("Asha Test", "07700 900123");

        Assert.Single(customers.Customers);
        Assert.Equal(customer.Id, customers.Customers[0].Id);
    }

    [Fact]
    public async Task Registering_with_a_bad_phone_number_is_refused_and_nothing_is_saved()
    {
        var customers = new FakeCustomerRepository(new FakeBookingRepository());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new RegisterCustomer(customers).ExecuteAsync("Asha Test", "call me"));

        Assert.Empty(customers.Customers);
    }

    [Fact]
    public async Task Deleting_personal_data_clears_the_customer_and_records_the_deletion()
    {
        var bookings = new FakeBookingRepository();
        var customers = new FakeCustomerRepository(bookings);
        var register = new FakeDeletionRegister();
        var customer = await new RegisterCustomer(customers).ExecuteAsync("Asha Test", "07700 900123");

        var deleted = await new DeleteCustomerPersonalData(customers, register).ExecuteAsync(customer.Id, Now);

        Assert.True(deleted);
        Assert.Null(customer.Name);
        Assert.Null(customer.Phone);
        Assert.Single(register.Entries);
        Assert.Equal(customer.Id, register.Entries[0].CustomerId);
    }

    [Fact]
    public async Task Deleting_twice_changes_nothing_the_second_time()
    {
        var bookings = new FakeBookingRepository();
        var customers = new FakeCustomerRepository(bookings);
        var register = new FakeDeletionRegister();
        var customer = await new RegisterCustomer(customers).ExecuteAsync("Asha Test", "07700 900123");
        var deletion = new DeleteCustomerPersonalData(customers, register);

        var first = await deletion.ExecuteAsync(customer.Id, Now);
        var second = await deletion.ExecuteAsync(customer.Id, Now);

        Assert.True(first);
        Assert.False(second);
        Assert.Single(register.Entries);
    }

    [Fact]
    public async Task Deletion_is_refused_while_the_customer_has_an_upcoming_booking()
    {
        var bookings = new FakeBookingRepository();
        var customers = new FakeCustomerRepository(bookings);
        var register = new FakeDeletionRegister();
        var customer = await new RegisterCustomer(customers).ExecuteAsync("Asha Test", "07700 900123");
        await new BookSlot(bookings).ExecuteAsync(Haircut, customer.Id, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now);

        var refusal = await Assert.ThrowsAsync<CustomerHasUpcomingBookingsException>(() =>
            new DeleteCustomerPersonalData(customers, register).ExecuteAsync(customer.Id, Now));

        Assert.Single(refusal.Starts);
        Assert.NotNull(customer.Name);
        Assert.Empty(register.Entries);
    }

    [Fact]
    public async Task A_cancelled_booking_does_not_block_deletion()
    {
        var bookings = new FakeBookingRepository();
        var customers = new FakeCustomerRepository(bookings);
        var register = new FakeDeletionRegister();
        var customer = await new RegisterCustomer(customers).ExecuteAsync("Asha Test", "07700 900123");
        var booking = (await new BookSlot(bookings).ExecuteAsync(Haircut, customer.Id, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now)).Booking;
        booking.Cancel(Now);

        var deleted = await new DeleteCustomerPersonalData(customers, register).ExecuteAsync(customer.Id, Now);

        Assert.True(deleted);
    }

    [Fact]
    public async Task A_booking_that_has_ended_does_not_block_deletion()
    {
        var bookings = new FakeBookingRepository();
        var customers = new FakeCustomerRepository(bookings);
        var register = new FakeDeletionRegister();
        var customer = await new RegisterCustomer(customers).ExecuteAsync("Asha Test", "07700 900123");
        await new BookSlot(bookings).ExecuteAsync(Haircut, customer.Id, new DateTime(2026, 12, 21, 10, 0, 0), SalonSchedule(), Now);

        // Two hours after the booking ended.
        var later = new DateTime(2026, 12, 21, 13, 0, 0);
        var deleted = await new DeleteCustomerPersonalData(customers, register).ExecuteAsync(customer.Id, later);

        Assert.True(deleted);
    }

    [Fact]
    public async Task Deleting_an_unknown_customer_is_refused()
    {
        var customers = new FakeCustomerRepository(new FakeBookingRepository());
        var register = new FakeDeletionRegister();

        await Assert.ThrowsAsync<CustomerNotFoundException>(() =>
            new DeleteCustomerPersonalData(customers, register).ExecuteAsync(Guid.NewGuid(), Now));

        Assert.Empty(register.Entries);
    }

    private static WeeklySchedule SalonSchedule()
    {
        var schedule = new WeeklySchedule();
        schedule.SetHours(DayOfWeek.Monday, new OpeningHours(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        return schedule;
    }
}
