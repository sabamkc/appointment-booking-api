using System.Net;

namespace AppointmentBooking.Api.Tests;

// The log says which customer a change was about, but never shows the customer's name or phone number.
[Collection("API database")]
public class DeletionLogTests
{
    private readonly SqlServerFixture _sql;

    public DeletionLogTests(SqlServerFixture sql)
    {
        _sql = sql;
    }

    [Fact]
    public async Task Deleting_personal_data_logs_the_customer_id_and_never_the_name_or_phone()
    {
        var connection = ApiTestDatabase.ConnectionString(_sql);
        await ApiTestDatabase.ResetAsync(connection);
        using var factory = new SalonApiFactory(connection);
        using var client = factory.CreateClient();
        var customerId = await ApiRequests.RegisterCustomerAsync(client, name: "Asha Test", phone: "07700 900123");

        var response = await ApiRequests.SendAsync(client, HttpMethod.Delete,
            $"/customers/{customerId}/personal-data", staffKey: SalonApiFactory.StaffKey);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var logged = string.Join("\n", factory.Logs.Messages);
        Assert.Contains(customerId.ToString(), logged);
        Assert.DoesNotContain("Asha", logged);
        Assert.DoesNotContain("07700", logged);
        Assert.DoesNotContain("900123", logged);
    }
}
