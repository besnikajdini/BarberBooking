using System.Security.Claims;
using BarberBooking.Api.Data;
using BarberBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarberBooking.Api.Endpoints;

public record AdminAppointmentDto(
    Guid Id, Guid BarberId, string BarberName, string ServiceName,
    string CustomerName, string CustomerPhone,
    DateTimeOffset StartUtc, DateTimeOffset EndUtc,
    string LocalStart, string LocalEnd, AppointmentStatus Status);

public record ManualAppointmentRequest(Guid BarberId, Guid ServiceId, DateTimeOffset StartUtc, string Name, string Phone);
public record UpdateStatusRequest(AppointmentStatus Status);

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization();
        admin.MapGet("/shop", GetShop);
        admin.MapGet("/appointments", GetAppointments);
        admin.MapPost("/appointments", CreateManualAppointment);
        admin.MapPatch("/appointments/{id:guid}/status", UpdateStatus);
    }

    // l'ID del negozio viene dal token: ogni barbiere vede solo il suo negozio
    private static Guid ShopIdOf(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("shop_id")!);

    private static async Task<IResult> GetShop(ClaimsPrincipal user, AppDbContext db)
    {
        var shopId = ShopIdOf(user);
        var shop = await db.Shops.AsNoTracking()
            .Include(s => s.Barbers)
            .Include(s => s.Services)
            .FirstOrDefaultAsync(s => s.Id == shopId);
        if (shop is null) return Results.NotFound();

        return Results.Ok(new ShopDto(
            shop.Name,
            shop.Slug,
            shop.Barbers.Where(b => b.IsActive).OrderBy(b => b.Name)
                .Select(b => new BarberDto(b.Id, b.Name)).ToList(),
            shop.Services.Where(s => s.IsActive).OrderBy(s => s.Name)
                .Select(s => new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.PriceChf)).ToList()));
    }

    private static async Task<IResult> GetAppointments(DateOnly date, ClaimsPrincipal user, AppDbContext db)
    {
        var shopId = ShopIdOf(user);
        var shop = await db.Shops.AsNoTracking().FirstAsync(s => s.Id == shopId);
        var tz = TimeZoneInfo.FindSystemTimeZoneById(shop.TimeZone);

        var dayStart = LocalMidnightUtc(date, tz);
        var dayEnd = LocalMidnightUtc(date.AddDays(1), tz);

        var appointments = await db.Appointments.AsNoTracking()
            .Include(a => a.Barber)
            .Include(a => a.Service)
            .Include(a => a.Customer)
            .Where(a => a.ShopId == shopId && a.Start < dayEnd && a.End > dayStart)
            .OrderBy(a => a.Start)
            .ToListAsync();

        return Results.Ok(appointments.Select(a => new AdminAppointmentDto(
            a.Id, a.BarberId, a.Barber!.Name, a.Service!.Name,
            a.Customer!.Name, a.Customer.Phone,
            a.Start, a.End,
            TimeZoneInfo.ConvertTime(a.Start, tz).ToString("HH:mm"),
            TimeZoneInfo.ConvertTime(a.End, tz).ToString("HH:mm"),
            a.Status)));
    }

    private static async Task<IResult> CreateManualAppointment(
        ManualAppointmentRequest req, ClaimsPrincipal user, AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Phone))
            return Results.BadRequest("Name und Telefonnummer sind erforderlich.");

        var shopId = ShopIdOf(user);
        var barber = await db.Barbers.FirstOrDefaultAsync(b => b.Id == req.BarberId && b.ShopId == shopId);
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == req.ServiceId && s.ShopId == shopId);
        if (barber is null || service is null) return Results.BadRequest("Barber oder Service ungültig.");

        var start = req.StartUtc.ToUniversalTime();
        var end = start.AddMinutes(service.DurationMinutes);

        // a mano il barbiere può prenotare anche fuori orario, ma mai sopra un altro appuntamento
        var overlap = await db.Appointments.AnyAsync(a =>
            a.BarberId == barber.Id && a.Status != AppointmentStatus.Cancelled &&
            a.Start < end && a.End > start);
        if (overlap) return Results.Conflict("Der Barber hat zu dieser Zeit schon einen Termin.");

        var phone = req.Phone.Replace(" ", "").Trim();
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.ShopId == shopId && c.Phone == phone);
        if (customer is null)
        {
            customer = new Customer { ShopId = shopId, Phone = phone };
            db.Customers.Add(customer);
        }
        customer.Name = req.Name.Trim();

        var appointment = new Appointment
        {
            ShopId = shopId,
            BarberId = barber.Id,
            ServiceId = service.Id,
            CustomerId = customer.Id,
            Start = start,
            End = end
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        return Results.Created($"/api/admin/appointments/{appointment.Id}", new { appointment.Id });
    }

    private static async Task<IResult> UpdateStatus(
        Guid id, UpdateStatusRequest req, ClaimsPrincipal user, AppDbContext db)
    {
        var shopId = ShopIdOf(user);
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id && a.ShopId == shopId);
        if (appointment is null) return Results.NotFound();

        appointment.Status = req.Status;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static DateTimeOffset LocalMidnightUtc(DateOnly date, TimeZoneInfo tz) =>
        new(TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), tz), TimeSpan.Zero);
}
