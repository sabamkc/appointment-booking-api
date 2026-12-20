namespace AppointmentBooking.Domain;

public class SalonService
{
    public SalonService(string name, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentException("A service must take some time.");
        }

        Id = Guid.NewGuid();
        Name = name;
        Duration = duration;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public TimeSpan Duration { get; private set; }
}
