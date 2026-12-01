namespace BarberBooking.Core.Entities;

public class Barber
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShopId { get; set; }
    public string Name { get; set; } = "";
    public string? Title { get; set; }          // es. "Fade-Spezialist"
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public List<WorkingHours> WorkingHours { get; set; } = [];
    public List<TimeOff> TimeOffs { get; set; } = [];
}
