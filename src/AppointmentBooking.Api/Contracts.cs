using AppointmentBooking.Domain;

namespace AppointmentBooking.Api;

// The JSON a customer sends to register.
public record CustomerRequest(string Name, string Phone);

// The JSON a customer sends to cancel. Only the customer who made the booking can cancel it.
public record CancelRequest(Guid CustomerId);

// The response to a successful registration: the id the customer keeps for booking and cancelling.
public record CustomerCreatedResponse(Guid Id);

// The JSON returned for a salon service. Duration is in minutes, not a TimeSpan.
public record ServiceResponse(Guid Id, string Name, int DurationMinutes)
{
    public static ServiceResponse From(SalonService service) =>
        new(service.Id, service.Name, (int)service.Duration.TotalMinutes);
}

// The JSON returned for a booking.
public record BookingResponse(Guid Id, Guid CustomerId, Guid ServiceId, DateTime Start, DateTime End, bool IsCancelled)
{
    public static BookingResponse From(Booking booking) =>
        new(booking.Id, booking.CustomerId, booking.ServiceId, booking.Start, booking.End, booking.IsCancelled);
}

// The staff view of a customer. The name and phone are null once their personal data has been deleted.
public record CustomerResponse(Guid Id, string? Name, string? Phone, DateTime? DeletedAt)
{
    public static CustomerResponse From(Customer customer) =>
        new(customer.Id, customer.Name, customer.Phone, customer.DeletedAt);
}
