using AppointmentBooking.Application;

namespace AppointmentBooking.Application.Tests;

// A stand-in for the deletion register file. It keeps the entries in memory.
public class FakeDeletionRegister : IDeletionRegister
{
    private readonly List<(Guid CustomerId, DateTime DeletedAt)> _entries = new();

    public Task RecordAsync(Guid customerId, DateTime deletedAt)
    {
        _entries.Add((customerId, deletedAt));
        return Task.CompletedTask;
    }

    // Test helper: lets a test check what was recorded.
    public IReadOnlyList<(Guid CustomerId, DateTime DeletedAt)> Entries => _entries;
}
