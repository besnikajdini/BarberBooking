using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace BarberBooking.Web.Services;

public record ShopDto(string Name, string Slug, string? Tagline, string? LogoUrl, List<BarberDto> Barbers, List<ServiceDto> Services);
public record BarberDto(Guid Id, string Name, string? Title, string? PhotoUrl);
public record ServiceDto(Guid Id, string Name, int DurationMinutes, decimal PriceChf);
public record SlotDto(DateTimeOffset StartUtc, string LocalTime);
public record CreateAppointmentRequest(Guid BarberId, Guid ServiceId, DateTimeOffset StartUtc, string Name, string Phone, string? Email);
public record AppointmentCreatedDto(Guid Id, string CancelToken, DateTimeOffset StartUtc, DateTimeOffset EndUtc);

public enum BookingResult { Success, SlotTaken, Error }
public enum CancelResult { Cancelled, NotFound, NotAllowed, Error }

public class BookingApiClient(HttpClient http)
{
    public async Task<ShopDto?> GetShopAsync(string slug)
    {
        var response = await http.GetAsync($"api/shops/{Uri.EscapeDataString(slug)}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ShopDto>();
    }

    public async Task<List<SlotDto>> GetSlotsAsync(string slug, Guid barberId, Guid serviceId, DateOnly date)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var url = $"api/shops/{Uri.EscapeDataString(slug)}/availability?barberId={barberId}&serviceId={serviceId}&date={day}";
        return await http.GetFromJsonAsync<List<SlotDto>>(url) ?? [];
    }

    public async Task<(BookingResult Result, AppointmentCreatedDto? Appointment)> BookAsync(string slug, CreateAppointmentRequest request)
    {
        var response = await http.PostAsJsonAsync($"api/shops/{Uri.EscapeDataString(slug)}/appointments", request);
        if (response.StatusCode == HttpStatusCode.Conflict) return (BookingResult.SlotTaken, null);
        if (!response.IsSuccessStatusCode) return (BookingResult.Error, null);
        return (BookingResult.Success, await response.Content.ReadFromJsonAsync<AppointmentCreatedDto>());
    }

    public async Task<CancelResult> CancelAsync(string cancelToken)
    {
        var response = await http.DeleteAsync($"api/appointments/{Uri.EscapeDataString(cancelToken)}");
        return response.StatusCode switch
        {
            HttpStatusCode.NoContent => CancelResult.Cancelled,
            HttpStatusCode.NotFound => CancelResult.NotFound,
            HttpStatusCode.BadRequest => CancelResult.NotAllowed,
            _ => CancelResult.Error
        };
    }
}
