namespace AppointmentBooking.Application;

// The use case: "delete this customer's name and phone number, and keep the booking history".
public class DeleteCustomerPersonalData
{
    private readonly ICustomerRepository _customers;
    private readonly IDeletionRegister _register;

    public DeleteCustomerPersonalData(ICustomerRepository customers, IDeletionRegister register)
    {
        _customers = customers;
        _register = register;
    }

    // Returns true when the personal data was deleted now, and false when it had already been deleted.
    public async Task<bool> ExecuteAsync(Guid customerId, DateTime now)
    {
        var customer = await _customers.GetAsync(customerId)
            ?? throw new CustomerNotFoundException(customerId);

        if (customer.IsDeleted)
        {
            return false;
        }

        // A booking that has not ended still needs the phone number, so deletion waits for it.
        var upcoming = await _customers.FindUpcomingBookingsAsync(customerId, now);
        if (upcoming.Count > 0)
        {
            throw new CustomerHasUpcomingBookingsException(upcoming.Select(b => b.Start).ToList());
        }

        // Recorded before the change, so a restored backup can always be cleared again.
        // If the change then fails, the register holds an extra id. A later restore would clear
        // that customer, whose deletion was already requested.
        await _register.RecordAsync(customerId, now);

        customer.ClearPersonalData(now);
        await _customers.SaveDeletionAsync(customer);
        return true;
    }
}
