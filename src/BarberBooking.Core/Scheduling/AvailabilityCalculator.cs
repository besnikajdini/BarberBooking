using BarberBooking.Core.Entities;

namespace BarberBooking.Core.Scheduling;

/// <summary>Un periodo in cui il barbiere è occupato (appuntamento o ferie), in UTC.</summary>
public record BusyInterval(DateTimeOffset Start, DateTimeOffset End);

public static class AvailabilityCalculator
{
    /// <summary>
    /// Restituisce gli orari di inizio liberi (in UTC) per un barbiere in un certo giorno.
    /// </summary>
    public static IReadOnlyList<DateTimeOffset> GetAvailableSlots(
        DateOnly date,
        TimeZoneInfo timeZone,
        IEnumerable<WorkingHours> workingHours,
        IEnumerable<BusyInterval> busy,
        int serviceDurationMinutes,
        DateTimeOffset now,
        int slotStepMinutes = 15,
        int minNoticeMinutes = 60)
    {
        var duration = TimeSpan.FromMinutes(serviceDurationMinutes);
        var step = TimeSpan.FromMinutes(slotStepMinutes);
        var earliest = now + TimeSpan.FromMinutes(minNoticeMinutes);
        var busyList = busy.ToList();
        var result = new List<DateTimeOffset>();

        var blocks = workingHours
            .Where(w => w.Day == date.DayOfWeek)
            .OrderBy(w => w.Start);

        foreach (var block in blocks)
        {
            var blockStart = ToUtc(date, block.Start, timeZone);
            var blockEnd = ToUtc(date, block.End, timeZone);

            for (var slot = blockStart; slot + duration <= blockEnd; slot += step)
            {
                var slotEnd = slot + duration;

                if (slot < earliest)
                    continue;

                // due intervalli si sovrappongono se uno inizia prima che l'altro finisca
                if (busyList.Any(b => slot < b.End && b.Start < slotEnd))
                    continue;

                result.Add(slot);
            }
        }

        return result;
    }

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, timeZone);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }
}
