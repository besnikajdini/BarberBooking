# ✂️ BarberBooking

![CI](https://github.com/besnikajdini/BarberBooking/actions/workflows/ci.yml/badge.svg)

Online appointment booking for barbershops: customers book in a few taps, barbers manage their day in a simple calendar.
Built with **C# / .NET 10**, **ASP.NET Core**, **Blazor** and **PostgreSQL**.

<!-- Add screenshots to docs/screenshots and uncomment:
<p>
  <img src="docs/screenshots/booking.png" width="260" />
  <img src="docs/screenshots/calendar.png" width="260" />
</p>
-->

## Features

**Customers**
- Choose barber → service → day → available time → enter details
- No account needed, mobile-first dark UI (German)
- Email confirmation and reminder 24 h before, with a one-click cancel link

**Barbers**
- Secure login (hashed passwords, JWT)
- Daily calendar with filter per barber
- Add appointments manually (phone calls, walk-ins)
- Mark appointments as completed, no-show or cancelled

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core Minimal APIs (.NET 10) |
| Frontend | Blazor (Interactive Server) |
| Database | PostgreSQL + Entity Framework Core |
| Auth | JWT bearer tokens, ASP.NET Core Identity password hasher |
| Email | MailKit (SMTP), Mailpit for local development |
| Tests | xUnit |
| CI | GitHub Actions |
| Dev environment | Docker Compose |

## Architecture

src/
BarberBooking.Core → domain entities + availability calculation (no dependencies)
BarberBooking.Api → REST API, EF Core, auth, background email worker
BarberBooking.Web → Blazor UI for customers and barbers
tests/
BarberBooking.Tests → unit tests for the scheduling logic
### Design decisions
- **Availability as pure logic** – slot calculation lives in `Core` and is fully unit tested (overlaps, lunch breaks, minimum notice, daylight saving time).
- **UTC everywhere** – times are stored in UTC and converted to the shop's time zone (`Europe/Zurich`) only for display.
- **Multi-tenant from day one** – every entity belongs to a `Shop`; barbers only see their own shop's data (shop ID comes from the JWT).
- **Double-booking protection** – the API re-checks availability right before saving.
- **Reliable notifications** – emails are sent by a background worker instead of during the request, so a booking never fails because of the mail server, and failed emails are retried automatically.
- **No secrets in the repo** – connection strings and the JWT key are stored in .NET User Secrets.

## Getting started

**Requirements:** .NET 10 SDK, Docker Desktop

```bash
# 1. start PostgreSQL and Mailpit
docker compose up -d

# 2. configure secrets (once)
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=barberbooking;Username=barber;Password=barber_dev_pw" --project src/BarberBooking.Api
dotnet user-secrets set "Jwt:Key" "<a-random-string-of-at-least-32-characters>" --project src/BarberBooking.Api

# 3. run API and web app (two terminals)
dotnet run --project src/BarberBooking.Api --launch-profile http
dotnet run --project src/BarberBooking.Web --launch-profile http
```

| URL | What |
|---|---|
| http://localhost:5059/fresh-cuts-aarau | Customer booking (demo shop) |
| http://localhost:5059/admin | Barber area – demo login `owner@freshcuts.ch` / `Demo1234!` |
| http://localhost:8025 | Mailpit – see all sent emails |

The database is migrated and filled with demo data automatically on startup (development only).

```bash
# run tests
dotnet test
```

## Roadmap
- [ ] SMS / WhatsApp reminders
- [ ] Manage working hours, holidays and services in the barber area
- [ ] Customer history and notes
- [ ] Deployment
- [ ] Statistics (revenue, popular services)

## Author
Besnik Ajdini – IT student (Informatikmittelschule Aarau)
