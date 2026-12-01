namespace BarberBooking.Core.Entities;

public class Service
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShopId { get; set; }
    public string Name { get; set; } = "";
    public int DurationMinutes { get; set; }
    public decimal PriceChf { get; set; }
    public bool IsActive { get; set; } = true;
}
