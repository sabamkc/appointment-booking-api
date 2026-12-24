using Microsoft.Extensions.Options;

namespace AppointmentBooking.Api.Tests;

public class SalonHoursValidatorTests
{
    [Fact]
    public void Valid_hours_pass()
    {
        var result = new SalonHoursValidator().Validate(null, Hours("09:00", "17:00"));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Close_before_open_fails()
    {
        var result = new SalonHoursValidator().Validate(null, Hours("17:00", "09:00"));

        Assert.True(result.Failed);
        Assert.Contains("Close must be after Open", result.FailureMessage);
    }

    [Fact]
    public void Times_that_are_not_times_fail()
    {
        var result = new SalonHoursValidator().Validate(null, Hours("nine", "17:00"));

        Assert.True(result.Failed);
    }

    private static SalonHoursOptions Hours(string open, string close)
    {
        var options = new SalonHoursOptions();
        options.Days[DayOfWeek.Monday] = new DayHoursOptions { Open = open, Close = close };
        return options;
    }
}
