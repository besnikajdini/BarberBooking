using BarberBooking.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarberBooking.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<Barber> Barbers => Set<Barber>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<TimeOff> TimeOffs => Set<TimeOff>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Shop>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.TimeZone).HasMaxLength(64);
            e.HasMany(x => x.Barbers).WithOne().HasForeignKey(x => x.ShopId);
            e.HasMany(x => x.Services).WithOne().HasForeignKey(x => x.ShopId);
        });

        b.Entity<Barber>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasMany(x => x.WorkingHours).WithOne().HasForeignKey(x => x.BarberId);
            e.HasMany(x => x.TimeOffs).WithOne().HasForeignKey(x => x.BarberId);
        });

        b.Entity<Service>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.PriceChf).HasPrecision(8, 2);
        });

        b.Entity<TimeOff>(e => e.Property(x => x.Reason).HasMaxLength(200));

        b.Entity<Customer>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => new { x.ShopId, x.Phone }).IsUnique();
            e.HasOne<Shop>().WithMany().HasForeignKey(x => x.ShopId);
        });

        b.Entity<Appointment>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CancelToken).HasMaxLength(32);
            e.HasIndex(x => x.CancelToken).IsUnique();
            e.HasIndex(x => new { x.BarberId, x.Start });

            e.HasOne<Shop>().WithMany().HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Barber).WithMany().HasForeignKey(x => x.BarberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<StaffUser>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasOne<Shop>().WithMany().HasForeignKey(x => x.ShopId);
            e.HasOne<Barber>().WithMany().HasForeignKey(x => x.BarberId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
