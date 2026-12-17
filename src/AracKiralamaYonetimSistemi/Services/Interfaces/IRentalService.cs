using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Services.Interfaces;

/// <summary>
/// Kiralama taleplerinin yaşam döngüsünü, tarih çakışma kontrolünü ve teslim/iade kayıtlarını yönetir.
/// </summary>
public interface IRentalService
{
    /// <summary>Aracın seçilen yarı açık [StartDate, EndDate) aralığında müsait olup olmadığını kontrol eder.</summary>
    Task<bool> IsVehicleAvailableAsync(int vehicleId, DateTime startDate, DateTime endDate, int? excludeRentalId = null);

    /// <summary>Tarih ve müsaitlik kontrollerini yaparak rezervasyon anındaki günlük ücretle yeni talep oluşturur.</summary>
    Task<ServiceResult<Rental>> CreateRequestAsync(int customerId, int vehicleId, DateTime startDate, DateTime endDate);

    Task<List<Rental>> GetByCustomerAsync(int customerId);
    Task<List<Rental>> GetAllAsync(RentalStatus? statusFilter = null, string? searchText = null);

    /// <summary>Yalnızca Beklemede durumundaki talebin ilgili müşteri tarafından iptal edilmesini sağlar.</summary>
    Task<ServiceResult> CancelByCustomerAsync(int rentalId, int customerId);

    /// <summary>Müsaitliği yeniden doğrulayarak Beklemede talebini Onaylandı durumuna geçirir.</summary>
    Task<ServiceResult> ApproveAsync(int rentalId, int staffId);

    /// <summary>Beklemede durumundaki talebi personel tarafından reddeder.</summary>
    Task<ServiceResult> RejectAsync(int rentalId, int staffId, string? reason = null);

    /// <summary>Onaylı talebi Kiralandı durumuna geçirir; gecikmiş araç teslimini engeller ve teslim km/hasar kaydını oluşturur.</summary>
    Task<ServiceResult> DeliverVehicleAsync(int rentalId, int staffId, int pickupMileage, bool hasDamage, string? damageNotes);

    /// <summary>Kiralandı kaydını İade Edildi durumuna kapatır; iade km kontrolü, gecikme ücreti ve araç km güncellemesi yapar.</summary>
    Task<ServiceResult> ReturnVehicleAsync(int rentalId, int staffId, int returnMileage, bool hasDamage, string? damageNotes);
}