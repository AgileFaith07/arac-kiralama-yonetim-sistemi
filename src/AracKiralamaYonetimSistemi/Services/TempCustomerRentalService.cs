using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Harun'un tam RentalService implementasyonu birleştirilene kadar Müşteri kiralama, çakışma ve iptal akışını çalıştıran geçici servis.
/// </summary>
public class TempCustomerRentalService : IRentalService
{
    /// <summary>Aracın aktif/müsait durumunu ve [StartDate, EndDate) yarı açık tarih çakışmasını (gecikmiş kiralamalar dahil) kontrol eder.</summary>
    public async Task<bool> IsVehicleAvailableAsync(int vehicleId, DateTime startDate, DateTime endDate, int? excludeRentalId = null)
    {
        var reqStart = startDate.Date;
        var reqEnd = endDate.Date;
        if (reqEnd <= reqStart)
            return false;

        await using var db = new AppDbContext();
        var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == vehicleId);
        if (vehicle is null || vehicle.Status != VehicleStatus.Available)
            return false;

        var blockingRentals = await db.Rentals
            .AsNoTracking()
            .Where(r => r.VehicleId == vehicleId &&
                        (r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented) &&
                        (!excludeRentalId.HasValue || r.Id != excludeRentalId.Value))
            .ToListAsync();

        foreach (var existing in blockingRentals)
        {
            var existingStart = existing.StartDate.Date;
            var existingEnd = existing.EndDate.Date;

            // Gecikmiş aktif kiralama henüz iade edilmediği için efektif bitiş en az yarın kabul edilir
            if (existing.Status == RentalStatus.Rented && existingEnd < DateTime.Today)
                existingEnd = DateTime.Today.AddDays(1);

            if (reqStart < existingEnd && existingStart < reqEnd)
                return false;
        }

        return true;
    }

    /// <summary>Tarih ve müsaitlik kontrollerini doğrulayarak rezervasyon günlük ücretiyle yeni Beklemede talebi oluşturur.</summary>
    public async Task<ServiceResult<Rental>> CreateRequestAsync(int customerId, int vehicleId, DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var end = endDate.Date;

        if (start < DateTime.Today)
            return ServiceResult<Rental>.Fail("Başlangıç tarihi geçmiş bir tarih olamaz.");

        if (end <= start)
            return ServiceResult<Rental>.Fail("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.");

        var isAvailable = await IsVehicleAvailableAsync(vehicleId, start, end);
        if (!isAvailable)
            return ServiceResult<Rental>.Fail("Bu araç seçilen tarih aralığında müsait değildir.");

        try
        {
            await using var db = new AppDbContext();
            var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == vehicleId);
            if (vehicle is null || vehicle.Status != VehicleStatus.Available)
                return ServiceResult<Rental>.Fail("Bu araç seçilen tarih aralığında müsait değildir.");
            
            var hasOwnPendingOverlap = await db.Rentals.AnyAsync(r =>
                r.CustomerId == customerId &&
                r.VehicleId == vehicleId &&
                r.Status == RentalStatus.Pending &&
                start < r.EndDate && r.StartDate < end);

            if (hasOwnPendingOverlap)
                return ServiceResult<Rental>.Fail("Bu araç için seçilen tarih aralığında zaten beklemede olan bir talebiniz bulunmaktadır.");
            
            var days = (end - start).Days;
            var rental = new Rental
            {
                CustomerId = customerId,
                VehicleId = vehicleId,
                StartDate = start,
                EndDate = end,
                RentalDays = days,
                DailyRateSnapshot = vehicle.DailyRate,
                TotalPrice = days * vehicle.DailyRate,
                LateFee = 0m,
                Status = RentalStatus.Pending,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            db.Rentals.Add(rental);
            await db.SaveChangesAsync();

            return ServiceResult<Rental>.Ok(rental, $"{vehicle.DisplayName} için {days} günlük kiralama talebiniz oluşturuldu.");
        }
        catch (Exception)
        {
            return ServiceResult<Rental>.Fail("Kiralama talebi kaydedilirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Belirtilen müşterinin tüm kiralama taleplerini araç ve teslim/iade bilgileriyle birlikte en yeniden eskiye listeler.</summary>
    public async Task<List<Rental>> GetByCustomerAsync(int customerId)
    {
        await using var db = new AppDbContext();
        return await db.Rentals
            .AsNoTracking()
            .Include(r => r.Vehicle)
            .Include(r => r.Handovers)
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    /// <summary>Yalnızca Beklemede durumundaki talebin ilgili müşteri tarafından iptal edilmesini sağlar.</summary>
    public async Task<ServiceResult> CancelByCustomerAsync(int rentalId, int customerId)
    {
        try
        {
            await using var db = new AppDbContext();
            var rental = await db.Rentals.FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);
            if (rental is null)
                return ServiceResult.Fail("Kiralama talebi bulunamadı.");

            if (rental.Status != RentalStatus.Pending)
                return ServiceResult.Fail("Yalnızca beklemedeki kiralama talepleri iptal edilebilir.");

            rental.Status = RentalStatus.Cancelled;
            rental.UpdatedAt = DateTime.Now;
            await db.SaveChangesAsync();

            return ServiceResult.Ok("Kiralama talebiniz başarıyla iptal edildi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Talep iptal edilirken bir veritabanı hatası oluştu.");
        }
    }

    // Personel operasyonları Harun'un RentalService.cs sınıfı ile birleştirilecektir
    public Task<List<Rental>> GetAllAsync(RentalStatus? statusFilter = null, string? searchText = null) =>
        Task.FromResult(new List<Rental>());

    public Task<ServiceResult> ApproveAsync(int rentalId, int staffId) =>
        Task.FromResult(ServiceResult.Fail("Personel onay işlemi RentalService ile bağlanacaktır."));

    public Task<ServiceResult> RejectAsync(int rentalId, int staffId, string? reason = null) =>
        Task.FromResult(ServiceResult.Fail("Personel red işlemi RentalService ile bağlanacaktır."));

    public Task<ServiceResult> DeliverVehicleAsync(int rentalId, int staffId, int pickupMileage, bool hasDamage, string? damageNotes) =>
        Task.FromResult(ServiceResult.Fail("Araç teslim işlemi RentalService ile bağlanacaktır."));

    public Task<ServiceResult> ReturnVehicleAsync(int rentalId, int staffId, int returnMileage, bool hasDamage, string? damageNotes) =>
        Task.FromResult(ServiceResult.Fail("Araç iade işlemi RentalService ile bağlanacaktır."));
}