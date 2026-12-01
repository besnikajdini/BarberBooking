using BarberBooking.Core.Entities;

namespace BarberBooking.Api.Endpoints;

public record ShopDto(string Name, string Slug, string? Tagline, string? LogoUrl, List<BarberDto> Barbers, List<ServiceDto> Services);
public record BarberDto(Guid Id, string Name, string? Title, string? PhotoUrl);
public record ServiceDto(Guid Id, string Name, int DurationMinutes, decimal PriceChf);

public static class ShopMapping
{
    public static ShopDto ToDto(this Shop shop) => new(
        shop.Name,
        shop.Slug,
        shop.Tagline,
        shop.LogoUrl,
        shop.Barbers.Where(b => b.IsActive).OrderBy(b => b.Name)
            .Select(b => new BarberDto(b.Id, b.Name, b.Title, b.PhotoUrl)).ToList(),
        shop.Services.Where(s => s.IsActive).OrderBy(s => s.PriceChf).ThenBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.PriceChf)).ToList());
}
