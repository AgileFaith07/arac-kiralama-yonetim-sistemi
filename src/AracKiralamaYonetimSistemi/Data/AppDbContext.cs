using System;
using System.IO;
using AracKiralamaYonetimSistemi.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralamaYonetimSistemi.Data;

/// <summary>
/// EF Core üzerinden SQLite veritabanı bağlantısını, 4 temel tabloyu ve kısıt/ilişki kurallarını yönetir.
/// </summary>
public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<RentalHandover> RentalHandovers => Set<RentalHandover>();

    /// <summary>
    /// Taşınabilirlik için çalışma dizini altında göreceli SQLite veritabanı yolunu üretir.
    /// </summary>
    public static string DatabasePath
    {
        get
        {
            var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
            Directory.CreateDirectory(dataDir);
            return Path.Combine(dataDir, "arac_kiralama.db");
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={DatabasePath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(120);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Phone).IsRequired().HasMaxLength(30);
            entity.Property(u => u.Role).HasConversion<string>();
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.HasIndex(v => v.PlateNumber).IsUnique();
            entity.Property(v => v.PlateNumber).IsRequired().HasMaxLength(20);
            entity.Property(v => v.Brand).IsRequired().HasMaxLength(60);
            entity.Property(v => v.Model).IsRequired().HasMaxLength(60);
            entity.Property(v => v.Category).IsRequired().HasMaxLength(40);
            entity.Property(v => v.FuelType).IsRequired().HasMaxLength(30);
            entity.Property(v => v.Transmission).IsRequired().HasMaxLength(30);
            entity.Property(v => v.DailyRate).HasPrecision(10, 2);
            entity.Property(v => v.Status).HasConversion<string>();
        });

        modelBuilder.Entity<Rental>(entity =>
        {
            entity.Property(r => r.DailyRateSnapshot).HasPrecision(10, 2);
            entity.Property(r => r.TotalPrice).HasPrecision(12, 2);
            entity.Property(r => r.LateFee).HasPrecision(12, 2);
            entity.Property(r => r.Status).HasConversion<string>();

            entity.HasOne(r => r.Customer)
                  .WithMany(u => u.Rentals)
                  .HasForeignKey(r => r.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.ApprovedByStaff)
                  .WithMany()
                  .HasForeignKey(r => r.ApprovedByStaffId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(r => r.Vehicle)
                  .WithMany(v => v.Rentals)
                  .HasForeignKey(r => r.VehicleId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RentalHandover>(entity =>
        {
            entity.Property(h => h.HandoverType).HasConversion<string>();

            entity.HasOne(h => h.Rental)
                  .WithMany(r => r.Handovers)
                  .HasForeignKey(h => h.RentalId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(h => h.Staff)
                  .WithMany(u => u.Handovers)
                  .HasForeignKey(h => h.StaffId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}