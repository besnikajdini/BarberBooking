namespace BarberBooking.Core.Entities;

public enum AppointmentStatus { Booked, Cancelled, Completed, NoShow }

public class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShopId { get; set; }
    public Guid BarberId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid CustomerId { get; set; }

    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Booked;

    public string CancelToken { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ConfirmationSentAt { get; set; }
    public DateTimeOffset? ReminderSentAt { get; set; }

    public Barber? Barber { get; set; }
    public Service? Service { get; set; }
    public Customer? Customer { get; set; }
}
