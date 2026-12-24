namespace AppointmentBooking.Infrastructure;

// The database row for the salon's chair. Every saved booking changes this row,
// so two bookings that save from the same copy of it cannot both succeed.
public class Chair
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // Goes up by one for every change that bookings depend on: a saved booking, or a deletion of personal data.
    // Its value is not used, only the change matters.
    public int BookingCount { get; set; }

    // SQL Server sets this on every change. EF checks it when saving.
    public byte[]? RowVersion { get; set; }
}
