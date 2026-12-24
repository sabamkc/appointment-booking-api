using System.Net;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Api.Tests;

// Tests the customer endpoints: registration, staff access, and the deletion of personal data.
// They share the API test database with BookingApiTests, so they use the same collection.
[Collection("API database")]
public class CustomerApiTests
{
    private static readonly DateTime Monday = ApiRequests.Monday;
    private readonly SqlServerFixture _sql;

    public CustomerApiTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    [Fact]
    public async Task Staff_endpoints_refuse_a_request_without_the_key()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var response = await ApiRequests.SendAsync(client, HttpMethod.Get, $"/customers/{customerId}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_endpoints_refuse_a_wrong_key()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var response = await ApiRequests.SendAsync(client, HttpMethod.Get,
            $"/customers/{customerId}", staffKey: "not-the-key");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_can_read_a_customer_and_deleting_clears_the_details_and_is_recorded_without_them()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client, "Asha Test", "07700 900123");

        var before = await ApiRequests.SendAsync(client, HttpMethod.Get,
            $"/customers/{customerId}", staffKey: SalonApiFactory.StaffKey);
        var delete = await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{customerId}/personal-data", staffKey: SalonApiFactory.StaffKey);
        var after = await ApiRequests.SendAsync(client, HttpMethod.Get,
            $"/customers/{customerId}", staffKey: SalonApiFactory.StaffKey);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Contains("Asha Test", await before.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var afterText = await after.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Asha Test", afterText);
        Assert.DoesNotContain("07700 900123", afterText);
        Assert.Contains("deletedAt", afterText);

        var register = await File.ReadAllTextAsync(factory.RegisterPath);
        Assert.Contains(customerId.ToString("D"), register);
        Assert.DoesNotContain("Asha Test", register);
        Assert.DoesNotContain("07700 900123", register);
    }

    [Fact]
    public async Task Deleting_twice_returns_204_both_times()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var first = await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{customerId}/personal-data", staffKey: SalonApiFactory.StaffKey);
        var second = await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{customerId}/personal-data", staffKey: SalonApiFactory.StaffKey);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
    }

    [Fact]
    public async Task Deleting_is_refused_with_409_while_a_booking_has_not_ended()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);
        await ApiRequests.BookAsync(client, serviceId, customerId, Monday);

        var response = await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{customerId}/personal-data", staffKey: SalonApiFactory.StaffKey);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var register = File.Exists(factory.RegisterPath) ? await File.ReadAllTextAsync(factory.RegisterPath) : string.Empty;
        Assert.DoesNotContain(customerId.ToString("D"), register);
    }

    [Fact]
    public async Task A_deleted_customer_cannot_book()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);
        await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{customerId}/personal-data", staffKey: SalonApiFactory.StaffKey);

        var response = await ApiRequests.BookAsync(client, serviceId, customerId, Monday);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = ApiTestDatabase.CreateContext(connection);
        Assert.Empty(await db.Bookings.ToListAsync());
    }

    [Fact]
    public async Task Deleting_an_unknown_customer_is_refused_with_404()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var response = await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{Guid.NewGuid()}/personal-data", staffKey: SalonApiFactory.StaffKey);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_customer_with_a_bad_phone_number_is_refused_with_400()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var response = await ApiRequests.SendAsync(client, HttpMethod.Post, "/customers",
            new { name = "Asha Test", phone = "call me" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
