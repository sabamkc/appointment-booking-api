using AppointmentBooking.Api;
using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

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

var app = builder.Build();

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
app.MapPost("/customers", async (CustomerRequest request, RegisterCustomer registerCustomer) =>
{
    try
    {
        var customer = await registerCustomer.ExecuteAsync(request.Name, request.Phone);
        return Results.Created($"/customers/{customer.Id}", new CustomerCreatedResponse(customer.Id));
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Customer not allowed", detail: ex.Message, statusCode: 400);
    }
});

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
app.MapDelete("/customers/{id}/personal-data", async (Guid id, DeleteCustomerPersonalData deletion, TimeZoneInfo zone) =>
{
    try
    {
        await deletion.ExecuteAsync(id, SalonClock.Now(zone));
        return Results.NoContent();
    }
    catch (CustomerNotFoundException)
    {
        return Results.Problem(title: "Customer not found", statusCode: 404);
    }
    catch (CustomerHasUpcomingBookingsException ex)
    {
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
    TimeZoneInfo zone) =>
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
});

// 10. POST /bookings/{id}/cancel cancels a booking, if it is not too late and the customer owns it.
app.MapPost("/bookings/{id}/cancel", async (Guid id, CancelRequest request, CancelBooking cancelBooking, TimeZoneInfo zone) =>
{
    try
    {
        var booking = await cancelBooking.ExecuteAsync(id, request.CustomerId, SalonClock.Now(zone));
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
