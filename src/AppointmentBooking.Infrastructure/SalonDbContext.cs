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

    public DbSet<Chair> Chairs => Set<Chair>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A booking must point to a service that exists.
        modelBuilder.Entity<Booking>()
            .HasOne<SalonService>()
            .WithMany()
            .HasForeignKey(b => b.ServiceId);

        // Every booking changes the chair row. SQL Server sets RowVersion on each change,
        // so a booking that saves from an older copy of the row is refused.
        modelBuilder.Entity<Chair>()
            .Property(c => c.RowVersion)
            .IsRowVersion();

        // The salon has one chair. The migration adds it.
        modelBuilder.Entity<Chair>().HasData(new Chair
        {
            Id = new Guid("5b0c7e1a-3f2d-4c3e-9a10-000000000001"),
            Name = "Chair 1",
            BookingCount = 0
        });
    }
}
