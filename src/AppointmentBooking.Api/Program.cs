using AppointmentBooking.Api;
using AppointmentBooking.Domain;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Tell the app where the database is.
builder.Services.AddDbContext<SalonDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// 2. Read the salon's opening hours from appsettings.json, and keep them in memory.
var salonHours = builder.Configuration.GetSection("SalonHours").Get<SalonHoursOptions>() ?? new SalonHoursOptions();
builder.Services.AddSingleton(ScheduleFactory.From(salonHours));

var app = builder.Build();

// 3. In development only: add two example services if there are none yet.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();

    if (!db.Services.Any())
    {
        db.Services.Add(new Service("Haircut", TimeSpan.FromMinutes(60)));
        db.Services.Add(new Service("Colour", TimeSpan.FromMinutes(90)));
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
        .Where(b => b.ServiceId == id && !b.IsCancelled && b.Start >= dayStart && b.Start < dayEnd)
        .ToListAsync();

    var freeSlots = schedule.SlotsFor(date, service.Duration)
        .Where(slot => !bookings.Any(b => b.Overlaps(slot, slot + service.Duration)))
        .ToList();

    return Results.Ok(freeSlots);
});

// 6. POST /bookings books a slot. Returns 400 if a rule is broken, and 409 if the time is taken.
app.MapPost("/bookings", async (BookingRequest request, SalonDbContext db, WeeklySchedule schedule) =>
{
    var service = await db.Services.FindAsync(request.ServiceId);
    if (service is null)
    {
        return Results.Problem(title: "Service not found", statusCode: 404);
    }

    Booking booking;
    try
    {
        booking = new Booking(request.Start, service, schedule, DateTime.Now);
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Booking not allowed", detail: ex.Message, statusCode: 400);
    }

    var end = booking.End;
    var isTaken = await db.Bookings.AnyAsync(b =>
        b.ServiceId == service.Id && !b.IsCancelled && b.Start < end && request.Start < b.End);
    if (isTaken)
    {
        return Results.Problem(title: "Slot already taken", detail: "Another booking overlaps this time.", statusCode: 409);
    }

    db.Bookings.Add(booking);
    await db.SaveChangesAsync();

    return Results.Created($"/bookings/{booking.Id}", booking);
});

// 7. POST /bookings/{id}/cancel cancels a booking, if it is not too late.
app.MapPost("/bookings/{id}/cancel", async (Guid id, SalonDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null)
    {
        return Results.Problem(title: "Booking not found", statusCode: 404);
    }

    try
    {
        booking.Cancel(DateTime.Now);
    }
    catch (ArgumentException ex)
    {
        return Results.Problem(title: "Cancellation not allowed", detail: ex.Message, statusCode: 400);
    }

    await db.SaveChangesAsync();
    return Results.Ok(booking);
});

app.Run();
