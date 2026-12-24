using AppointmentBooking.Domain;

namespace AppointmentBooking.Application;

// The use case: "which start times are free for this service on this day?"
public class GetFreeSlots
{
    private readonly IBookingRepository _repository;

    public GetFreeSlots(IBookingRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<DateTime>> ExecuteAsync(SalonService service, DateTime date, WeeklySchedule schedule)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        var bookings = await _repository.FindBookingsOnDayAsync(dayStart, dayEnd);

        // Keep a start time only if no active booking overlaps the whole service.
        return schedule.SlotsFor(date, service.Duration)
            .Where(slot => !bookings.Any(b => b.Overlaps(slot, slot + service.Duration)))
            .ToList();
    }
}
