namespace BarberBooking.Core.Entities;

public enum StaffRole { Owner, Barber }

public class StaffUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShopId { get; set; }
    public Guid? BarberId { get; set; }          // collegato a un barbiere (opzionale per il titolare)
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public StaffRole Role { get; set; } = StaffRole.Owner;
}
