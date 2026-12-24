using Microsoft.Extensions.Options;

namespace AppointmentBooking.Api;

// Checks the SalonHours settings when the app starts. A bad setting stops the app there,
// instead of failing on the first booking.
public class SalonHoursValidator : IValidateOptions<SalonHoursOptions>
{
    public ValidateOptionsResult Validate(string? name, SalonHoursOptions options)
    {
        var errors = new List<string>();

        foreach (var (day, hours) in options.Days)
        {
            if (!TimeOnly.TryParse(hours.Open, out var open) || !TimeOnly.TryParse(hours.Close, out var close))
            {
                errors.Add($"{day}: Open and Close must be times such as 09:00.");
            }
            else if (close <= open)
            {
                errors.Add($"{day}: Close must be after Open.");
            }
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
