using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

// What BookSlot returns: the booking, and whether it was already there because the same key was sent before.
public record BookingResult(Booking Booking, bool IsReplay);
