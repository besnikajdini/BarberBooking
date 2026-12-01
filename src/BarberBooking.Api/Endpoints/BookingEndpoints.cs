using BarberBooking.Api.Data;
using BarberBooking.Core.Entities;
using BarberBooking.Core.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace BarberBooking.Api.Endpoints;

public record ShopDto(string Name, string Slug, List<BarberDto> Barbers, List<ServiceDto> Services);
public record BarberDto(Guid Id, string Name);
public record ServiceDto(Guid Id, string Name, int DurationMinutes, decimal PriceChf);
public record SlotDto(DateTimeOffset StartUtc, string LocalTime);
public record CreateAppointmentRequest(Guid BarberId, Guid ServiceId, DateTimeOffset StartUtc, string Name, string Phone, string? Email);
public record AppointmentCreatedDto(Guid Id, string CancelToken, DateTimeOffset StartUtc, DateTimeOffset EndUtc);

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var shops = app.MapGroup("/api/shops/{slug}");
        shops.MapGet("", GetShop);
        shops.MapGet("/availability", GetAvailability);
        shops.MapPost("/appointments", CreateAppointment);

        app.MapDelete("/api/appointments/{cancelToken}", CancelAppointment);
    }

    private static async Task<IResult> GetShop(string slug, AppDbContext db)
    {
        var shop = await db.Shops.AsNoTracking()
            .Include(s => s.Barbers)
            .Include(s => s.Services)
            .FirstOrDefaultAsync(s => s.Slug == slug);

        if (shop is null) return Results.NotFound();

        return Results.Ok(new ShopDto(
            shop.Name,
            shop.Slug,
            shop.Barbers.Where(b => b.IsActive).OrderBy(b => b.Name)
                .Select(b => new BarberDto(b.Id, b.Name)).ToList(),
            shop.Services.Where(s => s.IsActive).OrderBy(s => s.Name)
                .Select(s => new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.PriceChf)).ToList()));
    }

    private static async Task<IResult> GetAvailability(
        string slug, Guid barberId, Guid serviceId, DateOnly date, AppDbContext db, TimeProvider clock)
    {
        var shop = await db.Shops.AsNoTracking().FirstOrDefaultAsync(s => s.Slug == slug);
        if (shop is null) return Results.NotFound();

        var tz = TimeZoneInfo.FindSystemTimeZoneById(shop.TimeZone);
        var slots = await FindSlots(db, shop, tz, barberId, serviceId, date, clock.GetUtcNow());
        if (slots is null) return Results.NotFound();

        return Results.Ok(slots.Select(s =>
            new SlotDto(s, TimeZoneInfo.ConvertTime(s, tz).ToString("HH:mm"))));
    }

    private static async Task<IResult> CreateAppointment(
        string slug, CreateAppointmentRequest req, AppDbContext db, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Phone))
            return Results.BadRequest("Name und Telefonnummer sind erforderlich.");

        var shop = await db.Shops.FirstOrDefaultAsync(s => s.Slug == slug);
        if (shop is null) return Results.NotFound();

        var tz = TimeZoneInfo.FindSystemTimeZoneById(shop.TimeZone);
        var start = req.StartUtc.ToUniversalTime();
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(start, tz).DateTime);

        // ricontrolla che l'orario sia ancora libero (qualcun altro potrebbe averlo preso)
        var slots = await FindSlots(db, shop, tz, req.BarberId, req.ServiceId, localDate, clock.GetUtcNow());
        if (slots is null) return Results.NotFound();
        if (!slots.Contains(start)) return Results.Conflict("Dieser Termin ist nicht mehr verfügbar.");

        var service = await db.Services.FirstAsync(s => s.Id == req.ServiceId);
        var phone = req.Phone.Replace(" ", "").Trim();

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.ShopId == shop.Id && c.Phone == phone);
        if (customer is null)
        {
            customer = new Customer { ShopId = shop.Id, Phone = phone };
            db.Customers.Add(customer);
        }
        customer.Name = req.Name.Trim();
        if (!string.IsNullOrWhiteSpace(req.Email)) customer.Email = req.Email.Trim();

        var appointment = new Appointment
        {
            ShopId = shop.Id,
            BarberId = req.BarberId,
            ServiceId = service.Id,
            CustomerId = customer.Id,
            Start = start,
            End = start.AddMinutes(service.DurationMinutes)
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        return Results.Created($"/api/appointments/{appointment.Id}",
            new AppointmentCreatedDto(appointment.Id, appointment.CancelToken, appointment.Start, appointment.End));
    }

    private static async Task<IResult> CancelAppointment(string cancelToken, AppDbContext db, TimeProvider clock)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.CancelToken == cancelToken);
        if (appointment is null) return Results.NotFound();

        if (appointment.Status != AppointmentStatus.Booked || appointment.Start <= clock.GetUtcNow())
            return Results.BadRequest("Dieser Termin kann nicht mehr storniert werden.");

        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IReadOnlyList<DateTimeOffset>?> FindSlots(
        AppDbContext db, Shop shop, TimeZoneInfo tz, Guid barberId, Guid serviceId, DateOnly date, DateTimeOffset now)
    {
        var barber = await db.Barbers.AsNoTracking()
            .Include(b => b.WorkingHours)
            .FirstOrDefaultAsync(b => b.Id == barberId && b.ShopId == shop.Id && b.IsActive);
        var service = await db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.ShopId == shop.Id && s.IsActive);
        if (barber is null || service is null) return null;

        var dayStart = LocalMidnightUtc(date, tz);
        var dayEnd = LocalMidnightUtc(date.AddDays(1), tz);

        var appointments = await db.Appointments.AsNoTracking()
            .Where(a => a.BarberId == barberId
                        && a.Status != AppointmentStatus.Cancelled
                        && a.Start < dayEnd && a.End > dayStart)
            .Select(a => new BusyInterval(a.Start, a.End))
            .ToListAsync();

        var timeOffs = await db.TimeOffs.AsNoTracking()
            .Where(t => t.BarberId == barberId && t.Start < dayEnd && t.End > dayStart)
            .Select(t => new BusyInterval(t.Start, t.End))
            .ToListAsync();

        return AvailabilityCalculator.GetAvailableSlots(
            date, tz, barber.WorkingHours, appointments.Concat(timeOffs), service.DurationMinutes, now);
    }

    private static DateTimeOffset LocalMidnightUtc(DateOnly date, TimeZoneInfo tz) =>
        new(TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), tz), TimeSpan.Zero);
}
