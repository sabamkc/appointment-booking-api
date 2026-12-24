using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

// The use case: "a new customer gives a name and a phone number".
public class RegisterCustomer
{
    private readonly ICustomerRepository _customers;

    public RegisterCustomer(ICustomerRepository customers)
    {
        _customers = customers;
    }

    // Throws ArgumentException if the name or the phone number breaks a rule.
    public async Task<Customer> ExecuteAsync(string name, string phone)
    {
        var customer = new Customer(name, phone);
        await _customers.AddAsync(customer);
        return customer;
    }
}
