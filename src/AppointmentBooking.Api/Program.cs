using AppointmentBooking.Api;
using AppointmentBooking.Application;
using AppointmentBooking.Domain;
using AppointmentBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Tell the app where the database is.
builder.Services.AddDbContext<SalonDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// 2. Read the salon's opening hours from appsettings.json, and keep them in memory.
var salonHours = builder.Configuration.GetSection("SalonHours").Get<SalonHoursOptions>() ?? new SalonHoursOptions();
builder.Services.AddSingleton(ScheduleFactory.From(salonHours));

// 2b. The salon's time zone. "Now" is worked out in this zone.
var salonZone = TimeZoneInfo.FindSystemTimeZoneById(builder.Configuration["SalonTimeZone"] ?? "Europe/London");
builder.Services.AddSingleton(salonZone);

// 2c. The booking use case, and the repository it uses (the EF version, which talks to SQL Server).
//     Scoped, like the database context, so each request gets its own.
builder.Services.AddScoped<IBookingRepository, EfBookingRepository>();
builder.Services.AddScoped<BookSlot>();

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
//    Returns 400 if a rule is broken, and 409 if the time is taken.
app.MapPost("/bookings", async (BookingRequest request, SalonDbContext db, BookSlot bookSlot, WeeklySchedule schedule, TimeZoneInfo zone) =>
{
    // The API still finds the service itself. BookSlot receives the service object.
    var service = await db.Services.FindAsync(request.ServiceId);
    if (service is null)
    {
        return Results.Problem(title: "Service not found", statusCode: 404);
    }

    try
    {
        var booking = await bookSlot.ExecuteAsync(service, request.Start, schedule, SalonClock.Now(zone));
        return Results.Created($"/bookings/{booking.Id}", booking);
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Booking not allowed", detail: ex.Message, statusCode: 400);
    }
    catch (SlotTakenException ex)
    {
        return Results.Problem(title: "Slot already taken", detail: ex.Message, statusCode: 409);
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

app.Run();
