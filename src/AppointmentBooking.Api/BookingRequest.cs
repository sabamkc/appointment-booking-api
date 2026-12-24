namespace AppointmentBooking.Api;

// The JSON body sent to POST /bookings.
public record BookingRequest(Guid ServiceId, Guid CustomerId, DateTime Start);
