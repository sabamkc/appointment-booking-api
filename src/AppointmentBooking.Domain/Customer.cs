namespace AppointmentBooking.Domain;

// A customer's contact details. Deleting personal data clears the name and phone,
// but keeps the row, so the booking history still points to a customer.
public class Customer
{
    // Used only when the database loads a customer.
    private Customer()
    {
    }

    public Customer(string name, string phone)
    {
        var trimmedName = (name ?? string.Empty).Trim();
        if (trimmedName.Length == 0)
        {
            throw new ArgumentException("A customer needs a name.");
        }

        if (trimmedName.Length > 100)
        {
            throw new ArgumentException("The name can be at most 100 characters.");
        }

        var trimmedPhone = (phone ?? string.Empty).Trim();
        if (!IsValidPhone(trimmedPhone))
        {
            throw new ArgumentException("A phone number has 7 to 15 digits, and may contain spaces and + - ( ).");
        }

        Id = Guid.NewGuid();
        Name = trimmedName;
        Phone = trimmedPhone;
    }

    public Guid Id { get; private set; }

    // Both are null after personal data has been deleted.
    public string? Name { get; private set; }

    public string? Phone { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    // Clears the name and the phone. Calling it again changes nothing.
    public void ClearPersonalData(DateTime deletedAt)
    {
        if (IsDeleted)
        {
            return;
        }

        Name = null;
        Phone = null;
        DeletedAt = deletedAt;
    }

    private static bool IsValidPhone(string phone)
    {
        var onlyPhoneCharacters = phone.All(c => char.IsDigit(c) || " +-()".Contains(c));
        var digitCount = phone.Count(c => char.IsDigit(c));
        return onlyPhoneCharacters && digitCount is >= 7 and <= 15;
    }
}
