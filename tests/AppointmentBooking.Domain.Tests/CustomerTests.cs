namespace AppointmentBooking.Domain.Tests;

public class CustomerTests
{
    [Fact]
    public void A_customer_with_a_name_and_phone_is_created()
    {
        var customer = new Customer("Asha Test", "07700 900123");

        Assert.Equal("Asha Test", customer.Name);
        Assert.Equal("07700 900123", customer.Phone);
        Assert.False(customer.IsDeleted);
    }

    [Fact]
    public void A_blank_name_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new Customer("   ", "07700 900123"));
    }

    [Fact]
    public void A_phone_number_with_letters_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new Customer("Asha Test", "call me"));
    }

    [Fact]
    public void A_phone_number_that_is_too_short_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new Customer("Asha Test", "12345"));
    }

    [Fact]
    public void Clearing_personal_data_removes_the_name_and_phone_and_marks_the_customer_deleted()
    {
        var customer = new Customer("Asha Test", "07700 900123");
        var deletedAt = new DateTime(2026, 12, 24, 10, 0, 0);

        customer.ClearPersonalData(deletedAt);

        Assert.Null(customer.Name);
        Assert.Null(customer.Phone);
        Assert.Equal(deletedAt, customer.DeletedAt);
        Assert.True(customer.IsDeleted);
    }

    [Fact]
    public void Clearing_personal_data_twice_keeps_the_first_deletion_time()
    {
        var customer = new Customer("Asha Test", "07700 900123");
        var first = new DateTime(2026, 12, 24, 10, 0, 0);

        customer.ClearPersonalData(first);
        customer.ClearPersonalData(new DateTime(2026, 12, 25, 10, 0, 0));

        Assert.Equal(first, customer.DeletedAt);
    }
}
