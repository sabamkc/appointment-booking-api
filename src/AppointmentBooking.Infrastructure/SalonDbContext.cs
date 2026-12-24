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

    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A booking must point to a service that exists.
        modelBuilder.Entity<Booking>()
            .HasOne<SalonService>()
            .WithMany()
            .HasForeignKey(b => b.ServiceId);

        // A booking belongs to a customer. Customers are never removed, only their personal data
        // is cleared, so the booking history always has someone to point to.
        modelBuilder.Entity<Booking>()
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Customer>()
            .Property(c => c.Name)
            .HasMaxLength(100);

        modelBuilder.Entity<Customer>()
            .Property(c => c.Phone)
            .HasMaxLength(20);

        // A client's idempotency key belongs to at most one booking. Bookings without a key store NULL,
        // and the filter lets those share it.
        modelBuilder.Entity<Booking>()
            .Property(b => b.IdempotencyKey)
            .HasMaxLength(64);

        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");

        // The availability query finds the bookings on a day, so it needs an index on Start.
        // The overlap check finds bookings that end after the new start, so it needs an index on End.
        // Each index also stores the other columns the query reads, so SQL Server does not
        // need to go back to the table for each row.
        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.Start)
            .IncludeProperties(b => new { b.End, b.IsCancelled, b.ServiceId });

        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.End)
            .IncludeProperties(b => new { b.Start, b.IsCancelled, b.ServiceId });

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
