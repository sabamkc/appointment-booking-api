using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Api.Tests;

// These tests send real HTTP requests to the API, which talks to the API test database.
// Tests in this class share one database, so they run one after another.
public class BookingApiTests
{
    private static readonly DateTime Monday = new DateTime(2027, 4, 5, 10, 0, 0);

    [Fact]
    public async Task Same_key_sent_twice_returns_the_same_booking()
    {
        var connection = ApiTestDatabase.ConnectionString();
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var first = await PostBookingAsync(client, serviceId, Monday, "key-abc");
        var second = await PostBookingAsync(client, serviceId, Monday, "key-abc");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(await BookingIdAsync(first), await BookingIdAsync(second));

        await using var db = ApiTestDatabase.CreateContext(connection);
        Assert.Single(await db.Bookings.ToListAsync());
    }

    [Fact]
    public async Task Same_key_for_a_different_time_is_refused_with_422()
    {
        var connection = ApiTestDatabase.ConnectionString();
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var first = await PostBookingAsync(client, serviceId, Monday, "key-xyz");
        var other = await PostBookingAsync(client, serviceId, Monday.AddHours(1), "key-xyz");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, other.StatusCode);
    }

    [Fact]
    public async Task Overlapping_booking_is_refused_with_409()
    {
        var connection = ApiTestDatabase.ConnectionString();
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var first = await PostBookingAsync(client, serviceId, Monday, null);
        var clash = await PostBookingAsync(client, serviceId, Monday.AddMinutes(30), null);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
    }

    [Fact]
    public async Task Key_longer_than_64_characters_is_refused_with_400()
    {
        var connection = ApiTestDatabase.ConnectionString();
        var serviceId = await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var response = await PostBookingAsync(client, serviceId, Monday, new string('k', 65));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_check_answers_200_when_the_database_works()
    {
        var connection = ApiTestDatabase.ConnectionString();
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    private static async Task<HttpResponseMessage> PostBookingAsync(
        HttpClient client, Guid serviceId, DateTime start, string? key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/bookings")
        {
            Content = JsonContent.Create(new { serviceId, start })
        };

        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request);
    }

    private static async Task<Guid> BookingIdAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetGuid();
    }
}
