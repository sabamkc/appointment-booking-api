namespace AppointmentBooking.Application;

// Records each deletion of personal data outside the database, so a restored backup can be cleared again.
// Holds only the customer id and the time. Never the name or the phone number.
public interface IDeletionRegister
{
    public Task RecordAsync(Guid customerId, DateTime deletedAt);
}
