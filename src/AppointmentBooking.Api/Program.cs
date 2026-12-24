using System.Globalization;
using System.Threading.RateLimiting;
using AppointmentBooking.Api;
using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 0. Logging with Serilog. The levels are set in appsettings.json (section Serilog).
//    The code logs ids only. It never logs a name or a phone number.
//    ClearProviders removes the default console logger, so each line is written once, by Serilog.
//    writeToProviders also passes each line to any other logger registered (the tests use one).
builder.Logging.ClearProviders();
builder.Host.UseSerilog((context, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console(),
    writeToProviders: true);

// 1. Tell the app where the database is.
builder.Services.AddDbContext<SalonDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// 2. The salon's opening hours come from appsettings.json (section SalonHours).
//    They are checked when the app starts, so a bad setting stops the app here.
builder.Services.AddOptions<SalonHoursOptions>()
    .Bind(builder.Configuration.GetSection("SalonHours"))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<SalonHoursOptions>, SalonHoursValidator>();
builder.Services.AddSingleton(sp =>
    ScheduleFactory.From(sp.GetRequiredService<IOptions<SalonHoursOptions>>().Value));

// 2b. The salon's time zone. "Now" is worked out in this zone.
var salonZone = TimeZoneInfo.FindSystemTimeZoneById(builder.Configuration["SalonTimeZone"] ?? "Europe/London");
builder.Services.AddSingleton(salonZone);

// 2c. The use cases, and the repositories they use. Scoped, like the database context,
//     so each request gets its own.
builder.Services.AddScoped<IBookingRepository, EfBookingRepository>();
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
builder.Services.AddScoped<IDeletionRegister>(_ => new FileDeletionRegister(
    builder.Configuration["DeletionRegister:Path"]
    ?? throw new InvalidOperationException(
        "Set DeletionRegister:Path to a file outside this repo and outside the database backups.")));
builder.Services.AddScoped<BookSlot>();
builder.Services.AddScoped<GetFreeSlots>();
builder.Services.AddScoped<CancelBooking>();
builder.Services.AddScoped<RegisterCustomer>();
builder.Services.AddScoped<DeleteCustomerPersonalData>();

// 2d. Staff endpoints need the key in StaffApiKey, sent as the X-Staff-Key header.
builder.Services.AddSingleton<StaffKeyFilter>();

// 2e. Health checks: the API answers, and the database answers.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<SalonDbContext>();

// 2f. Rate limits for the two open POST endpoints. Each client (one IP address) may make only so many.
//     The numbers are in appsettings.json (section RateLimits). A zero or negative number stops the app at start.
const string SignUpPolicy = "customer-sign-up";
const string BookingPolicy = "booking-requests";

builder.Services.AddOptions<RateLimitOptions>()
    .Bind(builder.Configuration.GetSection(RateLimitOptions.SectionName))
    .Validate(o => o.CustomerSignUpPerHour > 0 && o.BookingRequestsPerMinute > 0,
        "RateLimits: both limits must be numbers above zero. Check appsettings.json, section RateLimits.")
    .ValidateOnStart();

builder.Services.AddRateLimiter(options =>
{
    // A refused request gets 429 "too many requests". The default answer would be 503.
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(SignUpPolicy, context =>
    {
        var limit = context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value.CustomerSignUpPerHour;
        return RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0
        });
    });

    options.AddPolicy(BookingPolicy, context =>
    {
        var limit = context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value.BookingRequestsPerMinute;
        return RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        // Tell the client when it may try again, when the limiter knows the answer.
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers["Retry-After"] =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        await Results.Problem(
            title: "Too many requests",
            detail: "Please wait a while before trying again.",
            statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(context.HttpContext);
    };
});

// One client is one IP address. It is only a key in memory, and it is never logged.
static string ClientKey(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

var app = builder.Build();

// Logs one line per request: the method, the path, the status code and the time taken. Bodies are not logged.
app.UseSerilogRequestLogging();

// Checks the rate limits on the endpoints that ask for them (see RequireRateLimiting below).
app.UseRateLimiter();

// 3. In development only: add two example services if there are none yet.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();

    if (!db.Services.Any())
    {
        db.Services.Add(new SalonService("Haircut", TimeSpan.FromMinutes(60)));
        db.Services.Add(new SalonService("Colour", TimeSpan.FromMinutes(90)));
        db.SaveChanges();
    }
}

// 4. GET /services returns every service.
app.MapGet("/services", async (SalonDbContext db) =>
{
    var services = await db.Services.ToListAsync();
    return services.Select(ServiceResponse.From).ToList();
});

// 5. GET /services/{id}/slots?date=2026-12-21 returns the free start times on that day.
app.MapGet("/services/{id}/slots", async (Guid id, DateTime date, SalonDbContext db, GetFreeSlots freeSlots, WeeklySchedule schedule) =>
{
    var service = await db.Services.FindAsync(id);
    if (service is null)
    {
        return Results.Problem(title: "Service not found", statusCode: 404);
    }

    var slots = await freeSlots.ExecuteAsync(service, date, schedule);
    return Results.Ok(slots);
});

// 6. POST /customers registers a customer with a name and a phone number. Returns the id to keep.
app.MapPost("/customers", async (CustomerRequest request, RegisterCustomer registerCustomer, ILogger<Program> logger) =>
{
    try
    {
        var customer = await registerCustomer.ExecuteAsync(request.Name, request.Phone);
        logger.LogInformation("Customer {CustomerId} registered", customer.Id);
        return Results.Created($"/customers/{customer.Id}", new CustomerCreatedResponse(customer.Id));
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Customer not allowed", detail: ex.Message, statusCode: 400);
    }
}).RequireRateLimiting(SignUpPolicy);

// 7. GET /customers/{id} shows a customer's details to staff.
app.MapGet("/customers/{id}", async (Guid id, SalonDbContext db) =>
{
    var customer = await db.Customers.FindAsync(id);
    if (customer is null)
    {
        return Results.Problem(title: "Customer not found", statusCode: 404);
    }

    return Results.Ok(CustomerResponse.From(customer));
}).AddEndpointFilter<StaffKeyFilter>();

// 8. DELETE /customers/{id}/personal-data clears a customer's name and phone, for staff.
//    204 when it is deleted (or was already), 409 while the customer has upcoming bookings.
app.MapDelete("/customers/{id}/personal-data", async (Guid id, DeleteCustomerPersonalData deletion, TimeZoneInfo zone, ILogger<Program> logger) =>
{
    try
    {
        var deletedNow = await deletion.ExecuteAsync(id, SalonClock.Now(zone));
        if (deletedNow)
        {
            logger.LogInformation("Personal data cleared for customer {CustomerId}", id);
        }
        else
        {
            logger.LogInformation("Personal data was already cleared for customer {CustomerId}", id);
        }

        return Results.NoContent();
    }
    catch (CustomerNotFoundException)
    {
        return Results.Problem(title: "Customer not found", statusCode: 404);
    }
    catch (CustomerHasUpcomingBookingsException ex)
    {
        logger.LogInformation("Personal data not cleared for customer {CustomerId}: upcoming bookings", id);
        var starts = string.Join(", ", ex.Starts.Select(s => s.ToString("yyyy-MM-dd HH:mm")));
        return Results.Problem(
            title: "Customer has upcoming bookings",
            detail: $"{ex.Message} Starts: {starts}.",
            statusCode: 409);
    }
    catch (ConcurrentChangeException ex)
    {
        return Results.Problem(title: "Try again", detail: ex.Message, statusCode: 409);
    }
}).AddEndpointFilter<StaffKeyFilter>();

// 9. POST /bookings books a slot for a customer. BookSlot checks the rules and the clashes.
//    An optional Idempotency-Key header makes a repeated request return the same booking.
//    201 when booked, 200 for a repeated key, 400 for a broken rule or a bad key, 404 for an unknown
//    service or customer, 409 when the time is taken, 422 when a key is reused for another booking.
app.MapPost("/bookings", async (
    BookingRequest request,
    [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
    SalonDbContext db,
    BookSlot bookSlot,
    WeeklySchedule schedule,
    TimeZoneInfo zone,
    ILogger<Program> logger) =>
{
    if (idempotencyKey is not null && (idempotencyKey.Length == 0 || idempotencyKey.Length > 64))
    {
        return Results.Problem(title: "Bad Idempotency-Key", detail: "The key must be 1 to 64 characters.", statusCode: 400);
    }

    var service = await db.Services.FindAsync(request.ServiceId);
    if (service is null)
    {
        return Results.Problem(title: "Service not found", statusCode: 404);
    }

    // A customer whose personal details were deleted cannot book.
    var customer = await db.Customers.FindAsync(request.CustomerId);
    if (customer is null || customer.IsDeleted)
    {
        return Results.Problem(title: "Customer not found", statusCode: 404);
    }

    try
    {
        var result = await bookSlot.ExecuteAsync(
            service, request.CustomerId, request.Start, schedule, SalonClock.Now(zone), idempotencyKey);

        if (!result.IsReplay)
        {
            logger.LogInformation("Booking {BookingId} made for customer {CustomerId}", result.Booking.Id, result.Booking.CustomerId);
        }

        return result.IsReplay
            ? Results.Ok(BookingResponse.From(result.Booking))
            : Results.Created($"/bookings/{result.Booking.Id}", BookingResponse.From(result.Booking));
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Booking not allowed", detail: ex.Message, statusCode: 400);
    }
    catch (CustomerNotFoundException)
    {
        return Results.Problem(title: "Customer not found", statusCode: 404);
    }
    catch (SlotTakenException ex)
    {
        return Results.Problem(title: "Slot already taken", detail: ex.Message, statusCode: 409);
    }
    catch (IdempotencyKeyReusedException ex)
    {
        return Results.Problem(title: "Idempotency key reused", detail: ex.Message, statusCode: 422);
    }
}).RequireRateLimiting(BookingPolicy);

// 10. POST /bookings/{id}/cancel cancels a booking, if it is not too late and the customer owns it.
app.MapPost("/bookings/{id}/cancel", async (Guid id, CancelRequest request, CancelBooking cancelBooking, TimeZoneInfo zone, ILogger<Program> logger) =>
{
    try
    {
        var booking = await cancelBooking.ExecuteAsync(id, request.CustomerId, SalonClock.Now(zone));
        logger.LogInformation("Booking {BookingId} cancelled for customer {CustomerId}", booking.Id, booking.CustomerId);
        return Results.Ok(BookingResponse.From(booking));
    }
    catch (BookingNotFoundException)
    {
        return Results.Problem(title: "Booking not found", statusCode: 404);
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Cancellation not allowed", detail: ex.Message, statusCode: 400);
    }
});

// 11. GET /health answers 200 when the API and the database work, and 503 when they do not.
app.MapHealthChecks("/health");

app.Run();

// Lets the API tests start the app in memory.
public partial class Program { }
