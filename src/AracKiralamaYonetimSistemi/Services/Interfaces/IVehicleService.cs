using System.Collections.Generic;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Services.Interfaces;

/// <summary>
/// Araç filosu yönetimi (ekleme, düzenleme, bakım/pasifleştirme) ve 6 kriterli arama işlemlerini tanımlar.
/// </summary>
public interface IVehicleService
{
    Task<List<Vehicle>> GetAllAsync(bool includeInactive = false);

    /// <summary>Marka, model, kategori, yakıt, vites, günlük ücret aralığı ve hızlı arama metnine göre araçları filtreler.</summary>
    Task<List<Vehicle>> SearchAsync(
        string? searchText = null,
        string? brand = null,
        string? model = null,
        string? category = null,
        string? fuelType = null,
        string? transmission = null,
        decimal? minDailyRate = null,
        decimal? maxDailyRate = null,
        bool onlyAvailable = true);

    Task<Vehicle?> GetByIdAsync(int id);

    /// <summary>Plaka benzersizliği ve pozitif günlük ücret kontrolüyle yeni araç ekler.</summary>
    Task<ServiceResult<Vehicle>> AddAsync(Vehicle vehicle);

    /// <summary>Mevcut araç bilgilerini günceller; geçmiş kiralamaların ücret kaydını etkilemez.</summary>
    Task<ServiceResult> UpdateAsync(Vehicle vehicle);

    /// <summary>Aracın müsaitlik, bakım veya pasiflik durumunu günceller.</summary>
    Task<ServiceResult> UpdateStatusAsync(int vehicleId, VehicleStatus status);

    /// <summary>Kiralama geçmişi olmayan aracı siler; geçmiş kaydı varsa veri bütünlüğü için pasifleştirir.</summary>
    Task<ServiceResult> DeleteOrDeactivateAsync(int vehicleId);
}