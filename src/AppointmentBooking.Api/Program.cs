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
        return Results.NotFound();
    }

    var slots = schedule.SlotsFor(date, service.Duration);
    return Results.Ok(slots);
});

app.Run();
