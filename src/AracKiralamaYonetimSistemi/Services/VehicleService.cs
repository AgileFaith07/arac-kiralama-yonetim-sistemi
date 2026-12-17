using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services.Interfaces;
using AracKiralamaYonetimSistemi.Validators;
using Microsoft.EntityFrameworkCore;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// SQLite veritabanı üzerinde araç filosu yönetimi, 6 kriterli arama ve güvenli silme/pasifleştirme işlemlerini yürütür.
/// </summary>
public class VehicleService : IVehicleService
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    /// <summary>Plakayı büyük harf ve tek boşluk standardına getirir (ör. "34 abc  123" -> "34 ABC 123").</summary>
    private static string NormalizePlate(string plate)
    {
        var parts = plate.Trim().ToUpper(TrCulture).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts);
    }

    public async Task<List<Vehicle>> GetAllAsync(bool includeInactive = false)
    {
        await using var db = new AppDbContext();
        var query = db.Vehicles.AsNoTracking().AsQueryable();

        if (!includeInactive)
            query = query.Where(v => v.Status != VehicleStatus.Inactive);

        return await query
            .OrderBy(v => v.Brand)
            .ThenBy(v => v.Model)
            .ThenByDescending(v => v.Year)
            .ToListAsync();
    }

    /// <summary>Marka, model, kategori, yakıt, vites, günlük ücret aralığı ve hızlı arama metnine göre araçları filtreler.</summary>
    public async Task<List<Vehicle>> SearchAsync(
        string? searchText = null,
        string? brand = null,
        string? model = null,
        string? category = null,
        string? fuelType = null,
        string? transmission = null,
        decimal? minDailyRate = null,
        decimal? maxDailyRate = null,
        bool onlyAvailable = true)
    {
        await using var db = new AppDbContext();
        var query = db.Vehicles.AsNoTracking().AsQueryable();

        if (onlyAvailable)
            query = query.Where(v => v.Status == VehicleStatus.Available);
        else
            query = query.Where(v => v.Status != VehicleStatus.Inactive);

        // SQLite decimal karşılaştırması ve Türkçe büyük/küçük harf duyarlılığı için bellek içi güvenli filtreleme
        var vehicles = await query.ToListAsync();
        IEnumerable<Vehicle> filtered = vehicles;

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var term = searchText.Trim();
            filtered = filtered.Where(v =>
                ContainsTr(v.Brand, term) ||
                ContainsTr(v.Model, term) ||
                ContainsTr(v.PlateNumber, term) ||
                ContainsTr(v.Category, term) ||
                ContainsTr(v.FuelType, term));
        }

        if (!string.IsNullOrWhiteSpace(brand) && brand != "Tümü")
            filtered = filtered.Where(v => string.Equals(v.Brand, brand.Trim(), StringComparison.CurrentCultureIgnoreCase));

        if (!string.IsNullOrWhiteSpace(model) && model != "Tümü")
            filtered = filtered.Where(v => ContainsTr(v.Model, model.Trim()));

        if (!string.IsNullOrWhiteSpace(category) && category != "Tümü")
            filtered = filtered.Where(v => string.Equals(v.Category, category.Trim(), StringComparison.CurrentCultureIgnoreCase));

        if (!string.IsNullOrWhiteSpace(fuelType) && fuelType != "Tümü")
            filtered = filtered.Where(v => string.Equals(v.FuelType, fuelType.Trim(), StringComparison.CurrentCultureIgnoreCase));

        if (!string.IsNullOrWhiteSpace(transmission) && transmission != "Tümü")
            filtered = filtered.Where(v => string.Equals(v.Transmission, transmission.Trim(), StringComparison.CurrentCultureIgnoreCase));

        if (minDailyRate.HasValue)
            filtered = filtered.Where(v => v.DailyRate >= minDailyRate.Value);

        if (maxDailyRate.HasValue)
            filtered = filtered.Where(v => v.DailyRate <= maxDailyRate.Value);

        return filtered
            .OrderBy(v => v.DailyRate)
            .ThenBy(v => v.Brand)
            .ThenBy(v => v.Model)
            .ToList();
    }

    public async Task<Vehicle?> GetByIdAsync(int id)
    {
        await using var db = new AppDbContext();
        return await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
    }

    /// <summary>10 alan doğrulaması ve plaka benzersizliği kontrolüyle yeni aracı filoya ekler.</summary>
    public async Task<ServiceResult<Vehicle>> AddAsync(Vehicle vehicle)
    {
        var validation = ValidationHelper.ValidateVehicle(
            vehicle.PlateNumber, vehicle.Brand, vehicle.Model, vehicle.Year,
            vehicle.Category, vehicle.FuelType, vehicle.Transmission,
            vehicle.Mileage, vehicle.DailyRate);

        if (!validation.IsSuccess)
            return ServiceResult<Vehicle>.Fail(validation.Message);

        var normalizedPlate = NormalizePlate(vehicle.PlateNumber);

        try
        {
            await using var db = new AppDbContext();
            var plateExists = await db.Vehicles.AnyAsync(v => v.PlateNumber == normalizedPlate);
            if (plateExists)
                return ServiceResult<Vehicle>.Fail("Bu plaka zaten sisteme kayıtlıdır.");

            var newVehicle = new Vehicle
            {
                PlateNumber = normalizedPlate,
                Brand = vehicle.Brand.Trim(),
                Model = vehicle.Model.Trim(),
                Year = vehicle.Year,
                Category = vehicle.Category.Trim(),
                FuelType = vehicle.FuelType.Trim(),
                Transmission = vehicle.Transmission.Trim(),
                Mileage = vehicle.Mileage,
                ImagePath = string.IsNullOrWhiteSpace(vehicle.ImagePath) ? null : vehicle.ImagePath.Trim(),
                DailyRate = vehicle.DailyRate,
                Status = vehicle.Status,
                CreatedAt = DateTime.Now
            };

            db.Vehicles.Add(newVehicle);
            await db.SaveChangesAsync();

            return ServiceResult<Vehicle>.Ok(newVehicle, $"{newVehicle.PlateNumber} plakalı araç filoya eklendi.");
        }
        catch (Exception)
        {
            return ServiceResult<Vehicle>.Fail("Araç eklenirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Mevcut araç bilgilerini ve günlük ücreti günceller; eski kiralamaların tutarını etkilemez.</summary>
    public async Task<ServiceResult> UpdateAsync(Vehicle vehicle)
    {
        var validation = ValidationHelper.ValidateVehicle(
            vehicle.PlateNumber, vehicle.Brand, vehicle.Model, vehicle.Year,
            vehicle.Category, vehicle.FuelType, vehicle.Transmission,
            vehicle.Mileage, vehicle.DailyRate);

        if (!validation.IsSuccess)
            return ServiceResult.Fail(validation.Message);

        var normalizedPlate = NormalizePlate(vehicle.PlateNumber);

        try
        {
            await using var db = new AppDbContext();
            var existing = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicle.Id);
            if (existing is null)
                return ServiceResult.Fail("Güncellenecek araç bulunamadı.");

            var duplicatePlate = await db.Vehicles.AnyAsync(v => v.PlateNumber == normalizedPlate && v.Id != vehicle.Id);
            if (duplicatePlate)
                return ServiceResult.Fail("Bu plaka başka bir araçta zaten kayıtlıdır.");

            if (vehicle.Status != VehicleStatus.Available && existing.Status != vehicle.Status)
            {
                var hasActiveRental = await db.Rentals.AnyAsync(r =>
                    r.VehicleId == vehicle.Id &&
                    (r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented));

                if (hasActiveRental)
                    return ServiceResult.Fail("Onaylanmış veya aktif kiralaması bulunan araç bakıma ya da pasif duruma alınamaz.");
            }

            existing.PlateNumber = normalizedPlate;
            existing.Brand = vehicle.Brand.Trim();
            existing.Model = vehicle.Model.Trim();
            existing.Year = vehicle.Year;
            existing.Category = vehicle.Category.Trim();
            existing.FuelType = vehicle.FuelType.Trim();
            existing.Transmission = vehicle.Transmission.Trim();
            existing.Mileage = vehicle.Mileage;
            existing.ImagePath = string.IsNullOrWhiteSpace(vehicle.ImagePath) ? null : vehicle.ImagePath.Trim();
            existing.DailyRate = vehicle.DailyRate;
            existing.Status = vehicle.Status;

            await db.SaveChangesAsync();
            return ServiceResult.Ok($"{existing.PlateNumber} plakalı araç bilgileri güncellendi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Araç güncellenirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Aracın müsait, bakımda veya pasif durumunu aktif kiralama kontrolüyle günceller.</summary>
    public async Task<ServiceResult> UpdateStatusAsync(int vehicleId, VehicleStatus status)
    {
        try
        {
            await using var db = new AppDbContext();
            var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId);
            if (vehicle is null)
                return ServiceResult.Fail("Araç bulunamadı.");

            if (status != VehicleStatus.Available)
            {
                var hasActiveRental = await db.Rentals.AnyAsync(r =>
                    r.VehicleId == vehicleId &&
                    (r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented));

                if (hasActiveRental)
                    return ServiceResult.Fail("Onaylanmış veya aktif kiralaması bulunan araç bakıma ya da pasif duruma alınamaz.");
            }

            vehicle.Status = status;
            await db.SaveChangesAsync();

            var label = status switch
            {
                VehicleStatus.Available => "Müsait",
                VehicleStatus.Maintenance => "Bakımda",
                VehicleStatus.Inactive => "Pasif",
                _ => status.ToString()
            };

            return ServiceResult.Ok($"{vehicle.PlateNumber} plakalı aracın durumu '{label}' olarak güncellendi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Araç durumu güncellenirken bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Aktif kiralaması yoksa ve geçmiş kaydı da bulunmuyorsa aracı siler; geçmiş kaydı varsa pasifleştirir.</summary>
    public async Task<ServiceResult> DeleteOrDeactivateAsync(int vehicleId)
    {
        try
        {
            await using var db = new AppDbContext();
            var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId);
            if (vehicle is null)
                return ServiceResult.Fail("Araç bulunamadı.");

            var hasActiveRental = await db.Rentals.AnyAsync(r =>
                r.VehicleId == vehicleId &&
                (r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented));

            if (hasActiveRental)
                return ServiceResult.Fail("Onaylanmış veya aktif kiralaması bulunan araç silinemez ya da pasifleştirilemez.");

            var hasAnyRentalHistory = await db.Rentals.AnyAsync(r => r.VehicleId == vehicleId);
            if (hasAnyRentalHistory)
            {
                vehicle.Status = VehicleStatus.Inactive;
                await db.SaveChangesAsync();
                return ServiceResult.Ok($"{vehicle.PlateNumber} plakalı aracın geçmiş kiralama kayıtları bulunduğu için silinmeyip pasif duruma alındı.");
            }

            db.Vehicles.Remove(vehicle);
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"{vehicle.PlateNumber} plakalı araç sistemden kalıcı olarak silindi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Araç silme/pasifleştirme sırasında beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    private static bool ContainsTr(string source, string term)
    {
        return TrCulture.CompareInfo.IndexOf(source, term, CompareOptions.IgnoreCase) >= 0;
    }
}