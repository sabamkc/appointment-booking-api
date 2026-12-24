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

// 2c. The booking use case, and the repository it uses (the EF version, which talks to SQL Server).
//     Scoped, like the database context, so each request gets its own.
builder.Services.AddScoped<IBookingRepository, EfBookingRepository>();
builder.Services.AddScoped<BookSlot>();

// 2d. Health checks: the API answers, and the database answers.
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

// 4. GET /services returns every service in the database.
app.MapGet("/services", async (SalonDbContext db) =>
{
    var services = await db.Services.ToListAsync();
    return services;
});

// 5. GET /services/{id}/slots?date=2026-12-21 returns the free start times on that day.
app.MapGet("/services/{id}/slots", async (Guid id, DateTime date, SalonDbContext db, WeeklySchedule schedule) =>
{
    var service = await db.Services.FindAsync(id);
    if (service is null)
    {
        return Results.Problem(title: "Service not found", statusCode: 404);
    }

    var dayStart = date.Date;
    var dayEnd = dayStart.AddDays(1);
    var bookings = await db.Bookings
        .Where(b => !b.IsCancelled && b.Start >= dayStart && b.Start < dayEnd)
        .ToListAsync();

    var freeSlots = schedule.SlotsFor(date, service.Duration)
        .Where(slot => !bookings.Any(b => b.Overlaps(slot, slot + service.Duration)))
        .ToList();

    return Results.Ok(freeSlots);
});

// 6. POST /bookings books a slot. BookSlot checks the rules and the clashes.
//    An optional Idempotency-Key header makes a repeated request return the same booking.
//    201 when booked, 200 for a repeated key, 400 for a broken rule or a bad key,
//    404 for an unknown service, 409 when the time is taken, 422 when a key is reused for another booking.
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

    // The API still finds the service itself. BookSlot receives the service object.
    var service = await db.Services.FindAsync(request.ServiceId);
    if (service is null)
    {
        return Results.Problem(title: "Service not found", statusCode: 404);
    }

    try
    {
        var result = await bookSlot.ExecuteAsync(service, request.Start, schedule, SalonClock.Now(zone), idempotencyKey);
        return result.IsReplay
            ? Results.Ok(result.Booking)
            : Results.Created($"/bookings/{result.Booking.Id}", result.Booking);
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Booking not allowed", detail: ex.Message, statusCode: 400);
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

// 7. POST /bookings/{id}/cancel cancels a booking, if it is not too late.
app.MapPost("/bookings/{id}/cancel", async (Guid id, SalonDbContext db, TimeZoneInfo zone) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null)
    {
        return Results.Problem(title: "Booking not found", statusCode: 404);
    }

    try
    {
        booking.Cancel(SalonClock.Now(zone));
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Cancellation not allowed", detail: ex.Message, statusCode: 400);
    }

    await db.SaveChangesAsync();
    return Results.Ok(booking);
});

// 8. GET /health answers 200 when the API and the database work, and 503 when they do not.
app.MapHealthChecks("/health");

app.Run();

// Lets the API tests start the app in memory.
public partial class Program { }
