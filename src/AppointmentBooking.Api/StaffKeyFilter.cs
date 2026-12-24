using System.Security.Cryptography;
using System.Text;

namespace AppointmentBooking.Api;

// Lets a request through to a staff endpoint only when it sends the staff key in the X-Staff-Key header.
// If no key is configured, every staff request is refused.
public class StaffKeyFilter : IEndpointFilter
{
    private readonly byte[]? _expectedKey;

    public StaffKeyFilter(IConfiguration configuration)
    {
        var key = configuration["StaffApiKey"];
        _expectedKey = string.IsNullOrEmpty(key) ? null : Encoding.UTF8.GetBytes(key);
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var provided = Encoding.UTF8.GetBytes(context.HttpContext.Request.Headers["X-Staff-Key"].ToString());

        // Compare in constant time, so the response does not reveal how much of the key matched.
        if (_expectedKey is null || !CryptographicOperations.FixedTimeEquals(provided, _expectedKey))
        {
            return Results.Unauthorized();
        }

        return await next(context);
    }
}
