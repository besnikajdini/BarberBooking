using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BarberBooking.Web.Services;

public record LoginResponse(string Token, string ShopName, string ShopSlug, DateTimeOffset ExpiresAt);

public record AdminAppointmentDto(
    Guid Id, Guid BarberId, string BarberName, string ServiceName,
    string CustomerName, string CustomerPhone,
    DateTimeOffset StartUtc, DateTimeOffset EndUtc,
    string LocalStart, string LocalEnd, string Status);

public record ManualAppointmentRequest(Guid BarberId, Guid ServiceId, DateTimeOffset StartUtc, string Name, string Phone);

public class AdminApiClient(HttpClient http, AuthSession session)
{
    public async Task<LoginResponse?> LoginAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new { email, password });
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResponse>();
    }

    public async Task<ShopDto> GetShopAsync()
    {
        var response = await SendAsync(HttpMethod.Get, "api/admin/shop");
        return (await response.Content.ReadFromJsonAsync<ShopDto>())!;
    }

    public async Task<List<AdminAppointmentDto>> GetAppointmentsAsync(DateOnly date)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var response = await SendAsync(HttpMethod.Get, $"api/admin/appointments?date={day}");
        return await response.Content.ReadFromJsonAsync<List<AdminAppointmentDto>>() ?? [];
    }

    public async Task<BookingResult> CreateAppointmentAsync(ManualAppointmentRequest request)
    {
        var response = await SendAsync(HttpMethod.Post, "api/admin/appointments", request, ensureSuccess: false);
        if (response.StatusCode == HttpStatusCode.Conflict) return BookingResult.SlotTaken;
        return response.IsSuccessStatusCode ? BookingResult.Success : BookingResult.Error;
    }

    public async Task UpdateStatusAsync(Guid id, string status) =>
        await SendAsync(HttpMethod.Patch, $"api/admin/appointments/{id}/status", new { status });

    // aggiunge il token a ogni richiesta; se il token è scaduto → UnauthorizedAccessException
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, bool ensureSuccess = true)
    {
        if (session.Current is null) throw new UnauthorizedAccessException();

        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Current.Token);
        if (body is not null) request.Content = JsonContent.Create(body);

        var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized) throw new UnauthorizedAccessException();
        if (ensureSuccess) response.EnsureSuccessStatusCode();
        return response;
    }
}
