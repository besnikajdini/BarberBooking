using BarberBooking.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BarberBooking.Api.Data;

public static class DevSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<StaffUser> hasher)
    {
        if (!await db.Shops.AnyAsync())
            await SeedShopAsync(db);

        if (!await db.StaffUsers.AnyAsync())
        {
            var shop = await db.Shops.FirstAsync();
            var owner = new StaffUser { ShopId = shop.Id, Email = "owner@freshcuts.ch", Role = StaffRole.Owner };
            owner.PasswordHash = hasher.HashPassword(owner, "Demo1234!");
            db.StaffUsers.Add(owner);
            await db.SaveChangesAsync();
        }

        await BackfillDemoBrandingAsync(db);
    }

    private static async Task SeedShopAsync(AppDbContext db)
    {
        var shop = new Shop { Name = "Fresh Cuts Aarau", Slug = "fresh-cuts-aarau" };
        var marco = new Barber { ShopId = shop.Id, Name = "Marco" };
        var luca = new Barber { ShopId = shop.Id, Name = "Luca" };

        DayOfWeek[] workDays =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
        ];

        foreach (var barber in new[] { marco, luca })
        {
            foreach (var day in workDays)
            {
                barber.WorkingHours.Add(new WorkingHours { BarberId = barber.Id, Day = day, Start = new(9, 0), End = new(12, 0) });
                barber.WorkingHours.Add(new WorkingHours { BarberId = barber.Id, Day = day, Start = new(13, 0), End = new(18, 30) });
            }
            shop.Barbers.Add(barber);
        }

        shop.Services.Add(new Service { ShopId = shop.Id, Name = "Haarschnitt", DurationMinutes = 30, PriceChf = 35 });
        shop.Services.Add(new Service { ShopId = shop.Id, Name = "Haarschnitt + Bart", DurationMinutes = 45, PriceChf = 50 });
        shop.Services.Add(new Service { ShopId = shop.Id, Name = "Bart", DurationMinutes = 20, PriceChf = 20 });
        shop.Services.Add(new Service { ShopId = shop.Id, Name = "Kinderhaarschnitt", DurationMinutes = 20, PriceChf = 25 });

        db.Shops.Add(shop);
        await db.SaveChangesAsync();
    }

    // completa il negozio demo già esistente con i nuovi campi
    private static async Task BackfillDemoBrandingAsync(AppDbContext db)
    {
        var shop = await db.Shops.Include(s => s.Barbers).FirstOrDefaultAsync(s => s.Slug == "fresh-cuts-aarau");
        if (shop is null) return;

        shop.Tagline ??= "Barbershop · Aarau";
        foreach (var barber in shop.Barbers)
            barber.Title ??= barber.Name == "Marco" ? "Fade-Spezialist" : "Bart & Klassiker";

        await db.SaveChangesAsync();
    }
}
