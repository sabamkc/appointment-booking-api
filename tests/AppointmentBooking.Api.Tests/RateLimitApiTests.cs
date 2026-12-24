using System.Net;

namespace AppointmentBooking.Api.Tests;

// The two open POST endpoints refuse a client once that client has used up its limit.
[Collection("API database")]
public class RateLimitApiTests
{
    private readonly SqlServerFixture _sql;

    public RateLimitApiTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    [Fact]
    public async Task Sign_up_is_refused_with_429_and_Retry_After_once_the_hourly_limit_is_used()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection, signUpPerHour: 2);
        using var client = factory.CreateClient();

        var first = await ApiRequests.SendAsync(client, HttpMethod.Post, "/customers", new { name = "Asha Test", phone = "07700 900123" });
        var second = await ApiRequests.SendAsync(client, HttpMethod.Post, "/customers", new { name = "Ben Test", phone = "07700 900124" });
        var third = await ApiRequests.SendAsync(client, HttpMethod.Post, "/customers", new { name = "Cara Test", phone = "07700 900125" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.NotNull(third.Headers.RetryAfter);
    }

    [Fact]
    public async Task Booking_request_is_refused_with_429_once_the_minute_limit_is_used()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection, bookingsPerMinute: 1);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client);

        var first = await ApiRequests.BookAsync(client, serviceId, customerId, ApiRequests.Monday);
        var second = await ApiRequests.BookAsync(client, serviceId, customerId, ApiRequests.Monday.AddHours(2));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task A_zero_limit_stops_the_app_at_startup()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection, signUpPerHour: 0);

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("RateLimits", error.ToString());
    }
}
