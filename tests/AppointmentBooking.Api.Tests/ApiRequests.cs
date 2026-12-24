using System.Net.Http.Json;
using System.Text.Json;

namespace AppointmentBooking.Api.Tests;

// Small helpers that send the requests the API tests need.
internal static class ApiRequests
{
    // A Monday in the future, so bookings are allowed and the cancellation cutoff does not apply.
    public static readonly DateTime Monday = new DateTime(2027, 4, 5, 10, 0, 0);

    public static async Task<Guid> RegisterCustomerAsync(HttpClient client, string name = "Asha Test", string phone = "07700 900123")
    {
        var response = await SendAsync(client, HttpMethod.Post, "/customers", new { name, phone });
        response.EnsureSuccessStatusCode();
        return await IdAsync(response);
    }

    public static Task<HttpResponseMessage> BookAsync(
        HttpClient client, Guid serviceId, Guid customerId, DateTime start, string? idempotencyKey = null)
    {
        return SendAsync(client, HttpMethod.Post, "/bookings",
            new { serviceId, customerId, start }, idempotencyKey: idempotencyKey);
    }

    public static Task<HttpResponseMessage> CancelAsync(HttpClient client, Guid bookingId, Guid customerId)
    {
        return SendAsync(client, HttpMethod.Post, $"/bookings/{bookingId}/cancel", new { customerId });
    }

    public static async Task<Guid> IdAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetGuid();
    }

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        object? body = null,
        string? idempotencyKey = null,
        string? staffKey = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        if (staffKey is not null)
        {
            request.Headers.Add("X-Staff-Key", staffKey);
        }

        return await client.SendAsync(request);
    }
}
