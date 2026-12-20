using AppointmentBooking.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Infrastructure;

public class SalonDbContext : DbContext
{
    public SalonDbContext(DbContextOptions<SalonDbContext> options)
        : base(options)
    {
    }

    public DbSet<SalonService> Services => Set<SalonService>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A booking must point to a service that exists.
        modelBuilder.Entity<Booking>()
            .HasOne<SalonService>()
            .WithMany()
            .HasForeignKey(b => b.ServiceId);
    }
}
