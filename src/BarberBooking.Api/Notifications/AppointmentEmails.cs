using System.Globalization;
using System.Net;
using BarberBooking.Core.Entities;

namespace BarberBooking.Api.Notifications;

public static class AppointmentEmails
{
    private static readonly CultureInfo De = new("de-CH");

    public static EmailMessage Confirmation(Appointment a, Shop shop, DateTimeOffset localStart, string cancelUrl) =>
        new($"Terminbestätigung – {shop.Name}", Layout(shop.Name, $"""
            <p>Hallo {E(a.Customer!.Name)},</p>
            <p>dein Termin ist bestätigt:</p>
            {Details(a, localStart)}
            <p>Du erhältst vor deinem Termin eine Erinnerung.</p>
            {CancelLink(cancelUrl)}
            """));

    public static EmailMessage Reminder(Appointment a, Shop shop, DateTimeOffset localStart, string cancelUrl) =>
        new($"Erinnerung: Dein Termin bei {shop.Name}", Layout(shop.Name, $"""
            <p>Hallo {E(a.Customer!.Name)},</p>
            <p>wir erinnern dich an deinen Termin:</p>
            {Details(a, localStart)}
            <p>Kannst du nicht kommen? Bitte storniere rechtzeitig, damit jemand anderes den Platz bekommt.</p>
            {CancelLink(cancelUrl)}
            """));

    private static string Details(Appointment a, DateTimeOffset local) => $"""
        <table style="border-collapse:collapse;margin:16px 0">
          <tr><td style="padding:4px 16px 4px 0;color:#888">Service</td><td>{E(a.Service!.Name)}</td></tr>
          <tr><td style="padding:4px 16px 4px 0;color:#888">Barber</td><td>{E(a.Barber!.Name)}</td></tr>
          <tr><td style="padding:4px 16px 4px 0;color:#888">Datum</td><td>{local.ToString("dddd, d. MMMM yyyy", De)}</td></tr>
          <tr><td style="padding:4px 16px 4px 0;color:#888">Uhrzeit</td><td>{local.ToString("HH:mm", De)} Uhr</td></tr>
        </table>
        """;

    private static string CancelLink(string url) =>
        $"""<p><a href="{url}" style="color:#111">Termin stornieren</a></p>""";

    private static string Layout(string shopName, string content) => $"""
        <div style="font-family:Arial,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#111">
          <p style="text-transform:uppercase;letter-spacing:2px;font-size:12px;color:#888;margin:0 0 16px">{E(shopName)}</p>
          {content}
          <p style="font-size:12px;color:#888;margin-top:32px">Diese E-Mail wurde automatisch versendet.</p>
        </div>
        """;

    private static string E(string text) => WebUtility.HtmlEncode(text);
}
