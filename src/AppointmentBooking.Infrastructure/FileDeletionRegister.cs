using AppointmentBooking.Application;

namespace AppointmentBooking.Infrastructure;

// Appends one line per deletion to a file kept outside the database and its backups.
// Each line holds the customer id and the time, never a name or a phone number.
public class FileDeletionRegister : IDeletionRegister
{
    private readonly string _path;

    public FileDeletionRegister(string path)
    {
        _path = path;
    }

    public async Task RecordAsync(Guid customerId, DateTime deletedAt)
    {
        var line = $"{customerId:D}\t{deletedAt:O}{Environment.NewLine}";
        await File.AppendAllTextAsync(_path, line);
    }
}
