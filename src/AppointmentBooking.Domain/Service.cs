namespace AppointmentBooking.Domain;

public class Service
{
    public Service(string name, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentException("A service must take some time.");
        }

        Name = name;
        Duration = duration;
    }

    public string Name { get; }

    public TimeSpan Duration { get; }
}
