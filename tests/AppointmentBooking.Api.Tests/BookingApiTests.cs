using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Api.Tests;

// These tests send real HTTP requests to the API, which talks to the API test database.
// Both API test classes use that database, so they share one collection and run one after another.
[Collection("API database")]
public class BookingApiTests
{
    private static readonly DateTime Monday = ApiRequests.Monday;
    private readonly SqlServerFixture _sql;

    public BookingApiTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    [Fact]
    public async Task Same_key_sent_twice_returns_the_same_booking()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var first = await ApiRequests.BookAsync(client, serviceId, customerId, Monday, "key-abc");
        var second = await ApiRequests.BookAsync(client, serviceId, customerId, Monday, "key-abc");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(await ApiRequests.IdAsync(first), await ApiRequests.IdAsync(second));

        await using var db = ApiTestDatabase.CreateContext(connection);
        Assert.Single(await db.Bookings.ToListAsync());
    }

    [Fact]
    public async Task Same_key_for_a_different_time_is_refused_with_422()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var first = await ApiRequests.BookAsync(client, serviceId, customerId, Monday, "key-xyz");
        var other = await ApiRequests.BookAsync(client, serviceId, customerId, Monday.AddHours(1), "key-xyz");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, other.StatusCode);
    }

    [Fact]
    public async Task Overlapping_booking_is_refused_with_409()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var first = await ApiRequests.BookAsync(client, serviceId, customerId, Monday);
        var clash = await ApiRequests.BookAsync(client, serviceId, customerId, Monday.AddMinutes(30));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
    }

    [Fact]
    public async Task Key_longer_than_64_characters_is_refused_with_400()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var response = await ApiRequests.BookAsync(client, serviceId, customerId, Monday, new string('k', 65));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Booking_for_an_unknown_customer_is_refused_with_404()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var response = await ApiRequests.BookAsync(client, serviceId, Guid.NewGuid(), Monday);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cancelling_by_the_owner_frees_the_time()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);
        var bookingId = await ApiRequests.IdAsync(await ApiRequests.BookAsync(client, serviceId, customerId, Monday));

        var cancel = await ApiRequests.CancelAsync(client, bookingId, customerId);
        var rebook = await ApiRequests.BookAsync(client, serviceId, customerId, Monday);

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Created, rebook.StatusCode);
    }

    [Fact]
    public async Task Cancelling_someone_elses_booking_is_refused_with_404_and_the_booking_stays()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var owner = await ApiRequests.RegisterCustomerAsync(client, "Asha Test", "07700 900123");
        var other = await ApiRequests.RegisterCustomerAsync(client, "Ben Test", "07700 900456");
        var bookingId = await ApiRequests.IdAsync(await ApiRequests.BookAsync(client, serviceId, owner, Monday));

        var response = await ApiRequests.CancelAsync(client, bookingId, other);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = ApiTestDatabase.CreateContext(connection);
        Assert.False((await db.Bookings.FindAsync(bookingId))!.IsCancelled);
    }

    [Fact]
    public async Task Free_slots_leave_out_a_time_that_is_booked()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);
        await ApiRequests.BookAsync(client, serviceId, customerId, Monday);

        var response = await ApiRequests.SendAsync(client, HttpMethod.Get,
            $"/services/{serviceId}/slots?date=2027-04-05");
        var slots = await response.Content.ReadFromJsonAsync<List<DateTime>>() ?? new List<DateTime>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(new DateTime(2027, 4, 5, 9, 0, 0), slots);
        Assert.Contains(new DateTime(2027, 4, 5, 11, 0, 0), slots);
        Assert.DoesNotContain(Monday, slots);
    }

    [Fact]
    public async Task Health_check_answers_200_when_the_database_works()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
