using BarberBooking.Api.Data;
using BarberBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarberBooking.Api.Notifications;

/// <summary>
/// Ogni 30 secondi invia le conferme mancanti e i promemoria in scadenza.
/// Se un invio fallisce, viene ritentato al giro successivo.
/// </summary>
public class ReminderWorker(
    IServiceScopeFactory scopeFactory,
    IEmailSender email,
    TimeProvider clock,
    IConfiguration config,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                await ProcessAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Fehler beim Verarbeiten der Benachrichtigungen");
            }
        }
        while (await timer.WaitForNextTickAsync(ct));
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = clock.GetUtcNow();
        var hoursBefore = config.GetValue("Reminders:HoursBefore", 24);
        var reminderThreshold = now.AddHours(hoursBefore);
        var webUrl = (config["PublicWebUrl"] ?? "http://localhost:5059").TrimEnd('/');

        var pending = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Service)
            .Include(a => a.Barber)
            .Where(a => a.Status == AppointmentStatus.Booked
                        && a.Start > now
                        && a.Customer!.Email != null && a.Customer.Email != ""
                        && (a.ConfirmationSentAt == null
                            || (a.ReminderSentAt == null && a.Start <= reminderThreshold)))
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        var shopIds = pending.Select(a => a.ShopId).Distinct().ToList();
        var shops = await db.Shops.Where(s => shopIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);

        foreach (var a in pending)
        {
            var shop = shops[a.ShopId];
            var tz = TimeZoneInfo.FindSystemTimeZoneById(shop.TimeZone);
            var localStart = TimeZoneInfo.ConvertTime(a.Start, tz);
            var cancelUrl = $"{webUrl}/cancel/{a.CancelToken}";

            try
            {
                if (a.ConfirmationSentAt is null)
                {
                    await email.SendAsync(a.Customer!.Email!, a.Customer.Name,
                        AppointmentEmails.Confirmation(a, shop, localStart, cancelUrl), ct);
                    a.ConfirmationSentAt = now;

                    // prenotato a meno di 24h: la conferma basta, niente promemoria doppio
                    if (a.Start <= reminderThreshold) a.ReminderSentAt = now;
                }
                else
                {
                    await email.SendAsync(a.Customer!.Email!, a.Customer.Name,
                        AppointmentEmails.Reminder(a, shop, localStart, cancelUrl), ct);
                    a.ReminderSentAt = now;
                }

                await db.SaveChangesAsync(ct);
                logger.LogInformation("E-Mail für Termin {AppointmentId} gesendet", a.Id);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "E-Mail für Termin {AppointmentId} fehlgeschlagen, neuer Versuch später", a.Id);
            }
        }
    }
}
