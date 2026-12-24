namespace AppointmentBooking.Application;

// Thrown when no customer with this id has personal details (unknown, or deleted).
public class CustomerNotFoundException : Exception
{
    public CustomerNotFoundException(Guid customerId)
        : base("Customer not found.")
    {
        CustomerId = customerId;
    }

    public Guid CustomerId { get; }
}

// Thrown when personal data cannot be deleted yet, because the customer still has bookings that have not ended.
public class CustomerHasUpcomingBookingsException : Exception
{
    public CustomerHasUpcomingBookingsException(IReadOnlyList<DateTime> starts)
        : base("The customer has upcoming bookings. Cancel them, or wait until they have passed, before deleting personal data.")
    {
        Starts = starts;
    }

    public IReadOnlyList<DateTime> Starts { get; }
}

// Thrown when another change to the same salon data was saved first. The caller can try again.
public class ConcurrentChangeException : Exception
{
    public ConcurrentChangeException()
        : base("Another change was saved at the same time. Try again.")
    {
    }
}

// Thrown when no booking with this id belongs to this customer.
public class BookingNotFoundException : Exception
{
    public BookingNotFoundException(Guid bookingId)
        : base("Booking not found.")
    {
        BookingId = bookingId;
    }

    public Guid BookingId { get; }
}
