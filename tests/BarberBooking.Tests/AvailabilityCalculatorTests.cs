using BarberBooking.Core.Entities;
using BarberBooking.Core.Scheduling;

namespace BarberBooking.Tests;

public class AvailabilityCalculatorTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");
    private static readonly DateOnly Monday = new(2026, 12, 7);
    private static readonly DateTimeOffset LongAgo = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset Local(DateOnly date, int hour, int minute = 0)
    {
        var utc = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(hour, minute)), Zurich);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    private static WorkingHours Hours(DayOfWeek day, int from, int to) =>
        new() { Day = day, Start = new TimeOnly(from, 0), End = new TimeOnly(to, 0) };

    [Fact]
    public void Morning_shift_without_appointments_returns_all_slots()
    {
        var slots = AvailabilityCalculator.GetAvailableSlots(
            Monday, Zurich, [Hours(DayOfWeek.Monday, 9, 12)], [], 30, LongAgo);

        Assert.Equal(11, slots.Count);                   // 9:00, 9:15, ... 11:30
        Assert.Equal(Local(Monday, 9), slots[0]);
        Assert.Equal(Local(Monday, 11, 30), slots[^1]);  // 11:30 + 30 min = 12:00
    }

    [Fact]
    public void Existing_appointment_blocks_overlapping_slots()
    {
        BusyInterval[] busy = [new(Local(Monday, 10), Local(Monday, 10, 30))];

        var slots = AvailabilityCalculator.GetAvailableSlots(
            Monday, Zurich, [Hours(DayOfWeek.Monday, 9, 12)], busy, 30, LongAgo);

        Assert.Contains(Local(Monday, 9, 30), slots);       // finisce alle 10:00, ok
        Assert.DoesNotContain(Local(Monday, 9, 45), slots); // finirebbe alle 10:15
        Assert.DoesNotContain(Local(Monday, 10), slots);
        Assert.DoesNotContain(Local(Monday, 10, 15), slots);
        Assert.Contains(Local(Monday, 10, 30), slots);
    }

    [Fact]
    public void Day_without_working_hours_returns_no_slots()
    {
        var sunday = new DateOnly(2026, 12, 6);

        var slots = AvailabilityCalculator.GetAvailableSlots(
            sunday, Zurich, [Hours(DayOfWeek.Monday, 9, 12)], [], 30, LongAgo);

        Assert.Empty(slots);
    }

    [Fact]
    public void Lunch_break_is_respected()
    {
        var slots = AvailabilityCalculator.GetAvailableSlots(
            Monday, Zurich,
            [Hours(DayOfWeek.Monday, 9, 12), Hours(DayOfWeek.Monday, 13, 18)],
            [], 30, LongAgo);

        Assert.Contains(Local(Monday, 11, 30), slots);
        Assert.DoesNotContain(Local(Monday, 11, 45), slots);
        Assert.DoesNotContain(Local(Monday, 12), slots);
        Assert.Contains(Local(Monday, 13), slots);
    }

    [Fact]
    public void Slots_too_close_to_now_are_hidden()
    {
        var now = Local(Monday, 9, 20); // con 60 min di preavviso: niente prima delle 10:20

        var slots = AvailabilityCalculator.GetAvailableSlots(
            Monday, Zurich, [Hours(DayOfWeek.Monday, 9, 12)], [], 30, now);

        Assert.Equal(Local(Monday, 10, 30), slots[0]);
    }

    [Fact]
    public void Summer_time_is_converted_correctly()
    {
        var summerMonday = new DateOnly(2027, 6, 7);

        var slots = AvailabilityCalculator.GetAvailableSlots(
            summerMonday, Zurich, [Hours(DayOfWeek.Monday, 9, 12)], [], 30, LongAgo);

        // d'estate Zurigo è UTC+2, quindi 9:00 locali = 07:00 UTC
        Assert.Equal(new DateTimeOffset(2027, 6, 7, 7, 0, 0, TimeSpan.Zero), slots[0]);
    }
}
