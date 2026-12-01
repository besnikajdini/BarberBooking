namespace BarberBooking.Core.Entities;

public class Shop
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string TimeZone { get; set; } = "Europe/Zurich";
    public string? Tagline { get; set; }        // es. "Barbershop · Aarau"
    public string? LogoUrl { get; set; }

    public List<Barber> Barbers { get; set; } = [];
    public List<Service> Services { get; set; } = [];
}
