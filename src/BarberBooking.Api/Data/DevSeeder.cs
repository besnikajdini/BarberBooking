using BarberBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarberBooking.Api.Data;

public static class DevSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Shops.AnyAsync()) return;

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
}
