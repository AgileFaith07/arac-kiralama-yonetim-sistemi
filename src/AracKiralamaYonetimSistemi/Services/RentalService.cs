using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Kiralama taleplerinin tüm yaşam döngüsünü yürütür: tarih doğrulama, [Başlangıç, Bitiş) çakışma kontrolü,
/// onayda müsaitliğin yeniden kontrolü, durum makinesi, teslim/iade kayıtları ve gecikme ücreti hesabı.
/// </summary>
public class RentalService : IRentalService
{
    /// <summary>Yönergede birebir verilen müsaitlik/çakışma hata mesajı.</summary>
    public const string NotAvailableMessage = "Bu araç seçilen tarih aralığında müsait değildir.";

    private static readonly CultureInfo TrCulture = new("tr-TR");

    /// <summary>Aracın aktif olduğunu ve seçilen yarı açık [Başlangıç, Bitiş) aralığının onaylı/aktif kiralamalarla çakışmadığını kontrol eder.</summary>
    public async Task<bool> IsVehicleAvailableAsync(int vehicleId, DateTime startDate, DateTime endDate, int? excludeRentalId = null)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end <= start)
            return false;

        try
        {
            await using var db = new AppDbContext();
            var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == vehicleId);
            if (vehicle is null || vehicle.Status != VehicleStatus.Available)
                return false;

            return !await HasDateConflictAsync(db, vehicleId, start, end, excludeRentalId);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Tarih kuralları ve müsaitlik kontrolünden geçen talebi, rezervasyon anındaki günlük ücretle Beklemede olarak kaydeder.</summary>
    public async Task<ServiceResult<Rental>> CreateRequestAsync(int customerId, int vehicleId, DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var end = endDate.Date;

        var dateCheck = ValidateRequestDates(start, end);
        if (!dateCheck.IsSuccess)
            return ServiceResult<Rental>.Fail(dateCheck.Message);

        try
        {
            await using var db = new AppDbContext();

            var customer = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == customerId);
            if (customer is null || !customer.IsActive || customer.Role != UserRole.Customer)
                return ServiceResult<Rental>.Fail("Kiralama talebi yalnızca aktif müşteri hesaplarıyla oluşturulabilir.");

            var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == vehicleId);
            if (vehicle is null)
                return ServiceResult<Rental>.Fail("Seçilen araç bulunamadı.");

            if (vehicle.Status != VehicleStatus.Available || await HasDateConflictAsync(db, vehicleId, start, end, null))
                return ServiceResult<Rental>.Fail(NotAvailableMessage);

            var hasOwnPendingOverlap = await db.Rentals.AnyAsync(r =>
                r.CustomerId == customerId &&
                r.VehicleId == vehicleId &&
                r.Status == RentalStatus.Pending &&
                start < r.EndDate && r.StartDate < end);

            if (hasOwnPendingOverlap)
                return ServiceResult<Rental>.Fail("Bu araç için seçilen tarih aralığında zaten beklemede olan bir talebiniz bulunmaktadır.");

            var days = RentalPricing.CalculateRentalDays(start, end);
            var rental = new Rental
            {
                CustomerId = customerId,
                VehicleId = vehicleId,
                StartDate = start,
                EndDate = end,
                RentalDays = days,
                DailyRateSnapshot = vehicle.DailyRate,
                TotalPrice = RentalPricing.CalculateTotalPrice(days, vehicle.DailyRate),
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

    /// <summary>Müşterinin tüm kiralama kayıtlarını araç ve teslim/iade bilgileriyle en yeniden eskiye getirir.</summary>
    public async Task<List<Rental>> GetByCustomerAsync(int customerId)
    {
        try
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
        catch (Exception)
        {
            return new List<Rental>();
        }
    }

    /// <summary>Personel ekranları için tüm talepleri müşteri, araç ve teslim/iade bilgileriyle; durum ve arama metnine göre filtreli getirir.</summary>
    public async Task<List<Rental>> GetAllAsync(RentalStatus? statusFilter = null, string? searchText = null)
    {
        try
        {
            await using var db = new AppDbContext();
            var query = db.Rentals
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.Vehicle)
                .Include(r => r.ApprovedByStaff)
                .Include(r => r.Handovers)
                .AsQueryable();

            if (statusFilter.HasValue)
                query = query.Where(r => r.Status == statusFilter.Value);

            var rentals = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();

            if (string.IsNullOrWhiteSpace(searchText))
                return rentals;

            // Türkçe büyük/küçük harf duyarsız arama SQLite yerine bellekte yapılır
            var term = searchText.Trim().TrimStart('#');
            return rentals.Where(r =>
                    r.Id.ToString() == term ||
                    ContainsTr(r.Customer?.FullName, term) ||
                    ContainsTr(r.Customer?.Email, term) ||
                    ContainsTr(r.Customer?.Phone, term) ||
                    ContainsTr(r.Vehicle?.PlateNumber, term) ||
                    ContainsTr(r.Vehicle?.Brand, term) ||
                    ContainsTr(r.Vehicle?.Model, term))
                .ToList();
        }
        catch (Exception)
        {
            return new List<Rental>();
        }
    }

    /// <summary>Yalnızca Beklemede durumundaki talebin sahibi olan müşteri tarafından iptal edilmesini sağlar.</summary>
    public async Task<ServiceResult> CancelByCustomerAsync(int rentalId, int customerId)
    {
        try
        {
            await using var db = new AppDbContext();
            var rental = await db.Rentals.FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);
            if (rental is null)
                return ServiceResult.Fail("Kiralama talebi bulunamadı.");

            if (!RentalStateMachine.CanTransition(rental.Status, RentalStatus.Cancelled))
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

    /// <summary>Müsaitliği onay anında yeniden kontrol ederek Beklemede talebi Onaylandı durumuna geçirir.</summary>
    public async Task<ServiceResult> ApproveAsync(int rentalId, int staffId)
    {
        try
        {
            await using var db = new AppDbContext();
            var staffCheck = await EnsureStaffAsync(db, staffId);
            if (!staffCheck.IsSuccess)
                return staffCheck;

            await using var transaction = await db.Database.BeginTransactionAsync();

            var rental = await db.Rentals
                .Include(r => r.Vehicle)
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Id == rentalId);
            if (rental is null)
                return ServiceResult.Fail("Kiralama talebi bulunamadı.");

            var transition = RentalStateMachine.ValidateTransition(rental.Status, RentalStatus.Approved);
            if (!transition.IsSuccess)
                return transition;

            if (rental.StartDate.Date < DateTime.Today)
                return ServiceResult.Fail("Başlangıç tarihi geçmiş olan talep onaylanamaz; talebi reddedebilirsiniz.");

            // Onay anında yeniden kontrol: araç bakıma/pasife alınmış veya aynı tarihe başka talep onaylanmış olabilir
            if (rental.Vehicle is null || rental.Vehicle.Status != VehicleStatus.Available ||
                await HasDateConflictAsync(db, rental.VehicleId, rental.StartDate.Date, rental.EndDate.Date, rental.Id))
                return ServiceResult.Fail(NotAvailableMessage);

            rental.Status = RentalStatus.Approved;
            rental.ApprovedByStaffId = staffId;
            rental.RejectionReason = null;
            rental.UpdatedAt = DateTime.Now;

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Ok($"{rental.Customer?.FullName} adlı müşterinin {rental.Vehicle.DisplayName} talebi onaylandı.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Talep onaylanırken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Beklemede durumundaki talebi isteğe bağlı red nedeniyle Reddedildi durumuna geçirir.</summary>
    public async Task<ServiceResult> RejectAsync(int rentalId, int staffId, string? reason = null)
    {
        try
        {
            await using var db = new AppDbContext();
            var staffCheck = await EnsureStaffAsync(db, staffId);
            if (!staffCheck.IsSuccess)
                return staffCheck;

            var rental = await db.Rentals
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Id == rentalId);
            if (rental is null)
                return ServiceResult.Fail("Kiralama talebi bulunamadı.");

            var transition = RentalStateMachine.ValidateTransition(rental.Status, RentalStatus.Rejected);
            if (!transition.IsSuccess)
                return transition;

            rental.Status = RentalStatus.Rejected;
            rental.ApprovedByStaffId = staffId;
            rental.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            rental.UpdatedAt = DateTime.Now;
            await db.SaveChangesAsync();

            return ServiceResult.Ok($"{rental.Customer?.FullName} adlı müşterinin talebi reddedildi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Talep reddedilirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Onaylı talebi Kiralandı durumuna geçirir; gecikmiş/başka müşterideki aracın teslimini engeller ve teslim kaydını oluşturur.</summary>
    public async Task<ServiceResult> DeliverVehicleAsync(int rentalId, int staffId, int pickupMileage, bool hasDamage, string? damageNotes)
    {
        try
        {
            await using var db = new AppDbContext();
            var staffCheck = await EnsureStaffAsync(db, staffId);
            if (!staffCheck.IsSuccess)
                return staffCheck;

            await using var transaction = await db.Database.BeginTransactionAsync();

            var rental = await db.Rentals
                .Include(r => r.Vehicle)
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Id == rentalId);
            if (rental is null)
                return ServiceResult.Fail("Kiralama talebi bulunamadı.");

            var transition = RentalStateMachine.ValidateTransition(rental.Status, RentalStatus.Rented);
            if (!transition.IsSuccess)
                return transition;

            var today = DateTime.Today;
            if (today < rental.StartDate.Date)
                return ServiceResult.Fail($"Araç teslimi kiralama başlangıç tarihinden ({rental.StartDate:dd.MM.yyyy}) önce yapılamaz.");

            if (today >= rental.EndDate.Date)
                return ServiceResult.Fail("Kiralama süresi dolmuş onaylı talep için araç teslimi yapılamaz.");

            var vehicle = rental.Vehicle;
            if (vehicle is null)
                return ServiceResult.Fail("Kiralamaya ait araç bulunamadı.");

            if (vehicle.Status != VehicleStatus.Available)
                return ServiceResult.Fail("Bakımda veya pasif durumdaki araç teslim edilemez.");

            // Gecikmiş araç koruması: araç önceki müşteriden iade alınmadan yeniden teslim edilemez
            var activeRental = await db.Rentals.AsNoTracking()
                .FirstOrDefaultAsync(r => r.VehicleId == vehicle.Id && r.Status == RentalStatus.Rented && r.Id != rental.Id);
            if (activeRental is not null)
            {
                return ServiceResult.Fail(activeRental.EndDate.Date < today
                    ? "Bu araç önceki kiralamada iade tarihi geçmiş (gecikmiş) durumda; iade alınmadan yeniden teslim edilemez."
                    : "Bu araç şu anda başka bir müşteride kiralık; iade alınmadan teslim edilemez.");
            }

            var mileageCheck = ValidateHandoverInputs(pickupMileage, hasDamage, damageNotes);
            if (!mileageCheck.IsSuccess)
                return mileageCheck;

            if (pickupMileage < vehicle.Mileage)
                return ServiceResult.Fail($"Teslim kilometresi aracın kayıtlı kilometresinden ({vehicle.Mileage:N0} km) düşük olamaz.");

            rental.Status = RentalStatus.Rented;
            rental.UpdatedAt = DateTime.Now;
            vehicle.Mileage = pickupMileage;

            db.RentalHandovers.Add(new RentalHandover
            {
                RentalId = rental.Id,
                StaffId = staffId,
                HandoverType = HandoverType.Pickup,
                HandoverDate = DateTime.Now,
                Mileage = pickupMileage,
                HasDamage = hasDamage,
                DamageNotes = string.IsNullOrWhiteSpace(damageNotes) ? null : damageNotes.Trim()
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Ok($"{vehicle.PlateNumber} plakalı araç {rental.Customer?.FullName} adlı müşteriye teslim edildi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Araç teslim edilirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Kiralandı kaydını İade Edildi olarak kapatır; iade km kontrolü, gecikme ücreti ve araç km güncellemesini yapar.</summary>
    public async Task<ServiceResult> ReturnVehicleAsync(int rentalId, int staffId, int returnMileage, bool hasDamage, string? damageNotes)
    {
        try
        {
            await using var db = new AppDbContext();
            var staffCheck = await EnsureStaffAsync(db, staffId);
            if (!staffCheck.IsSuccess)
                return staffCheck;

            await using var transaction = await db.Database.BeginTransactionAsync();

            var rental = await db.Rentals
                .Include(r => r.Vehicle)
                .Include(r => r.Handovers)
                .FirstOrDefaultAsync(r => r.Id == rentalId);
            if (rental is null)
                return ServiceResult.Fail("Kiralama kaydı bulunamadı.");

            var transition = RentalStateMachine.ValidateTransition(rental.Status, RentalStatus.Returned);
            if (!transition.IsSuccess)
                return transition;

            var vehicle = rental.Vehicle;
            if (vehicle is null)
                return ServiceResult.Fail("Kiralamaya ait araç bulunamadı.");

            var inputCheck = ValidateHandoverInputs(returnMileage, hasDamage, damageNotes);
            if (!inputCheck.IsSuccess)
                return inputCheck;

            var pickupMileage = GetPickupMileage(rental);
            if (returnMileage < pickupMileage)
                return ServiceResult.Fail($"İade kilometresi teslim kilometresinden ({pickupMileage:N0} km) düşük olamaz.");

            var now = DateTime.Now;
            var overdueDays = RentalPricing.CalculateOverdueDays(rental.EndDate, now);
            rental.LateFee = RentalPricing.CalculateLateFee(rental.EndDate, now, rental.DailyRateSnapshot);
            rental.Status = RentalStatus.Returned;
            rental.UpdatedAt = now;
            vehicle.Mileage = Math.Max(vehicle.Mileage, returnMileage);

            db.RentalHandovers.Add(new RentalHandover
            {
                RentalId = rental.Id,
                StaffId = staffId,
                HandoverType = HandoverType.Return,
                HandoverDate = now,
                Mileage = returnMileage,
                HasDamage = hasDamage,
                DamageNotes = string.IsNullOrWhiteSpace(damageNotes) ? null : damageNotes.Trim()
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Ok(overdueDays > 0
                ? $"{vehicle.PlateNumber} plakalı araç iade alındı. {overdueDays} gün gecikme için {rental.LateFee:N0} ₺ gecikme ücreti hesaplandı."
                : $"{vehicle.PlateNumber} plakalı araç zamanında iade alındı.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Araç iade alınırken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Talep tarihleri için geçmiş başlangıç ve bitiş ≤ başlangıç kurallarını doğrular.</summary>
    public static ServiceResult ValidateRequestDates(DateTime startDate, DateTime endDate)
    {
        if (startDate.Date < DateTime.Today)
            return ServiceResult.Fail("Başlangıç tarihi geçmiş bir tarih olamaz.");

        if (endDate.Date <= startDate.Date)
            return ServiceResult.Fail("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.");

        return ServiceResult.Ok();
    }

    /// <summary>Kiralamanın teslim kaydındaki kilometreyi; kayıt yoksa aracın güncel kilometresini döndürür.</summary>
    public static int GetPickupMileage(Rental rental)
    {
        var pickup = rental.Handovers
            .Where(h => h.HandoverType == HandoverType.Pickup)
            .OrderByDescending(h => h.HandoverDate)
            .FirstOrDefault();

        return pickup?.Mileage ?? rental.Vehicle?.Mileage ?? 0;
    }

    /// <summary>
    /// Aynı araçta onaylı/aktif kiralamalarla yarı açık aralık çakışması arar: yeniBaşlangıç &lt; mevcutBitiş ve mevcutBaşlangıç &lt; yeniBitiş.
    /// İade tarihi geçmiş aktif kiralamanın bitişi, araç henüz dönmediği için en erken yarın kabul edilir.
    /// </summary>
    private static async Task<bool> HasDateConflictAsync(AppDbContext db, int vehicleId, DateTime start, DateTime end, int? excludeRentalId)
    {
        var blockingRentals = await db.Rentals
            .AsNoTracking()
            .Where(r => r.VehicleId == vehicleId &&
                        (r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented) &&
                        (!excludeRentalId.HasValue || r.Id != excludeRentalId.Value))
            .Select(r => new { r.StartDate, r.EndDate, r.Status })
            .ToListAsync();

        var today = DateTime.Today;
        foreach (var existing in blockingRentals)
        {
            var existingStart = existing.StartDate.Date;
            var existingEnd = existing.EndDate.Date;

            if (existing.Status == RentalStatus.Rented && existingEnd < today)
                existingEnd = today.AddDays(1);

            if (start < existingEnd && existingStart < end)
                return true;
        }

        return false;
    }

    /// <summary>İşlemi yapan kullanıcının aktif personel (veya yönetici) olduğunu doğrular.</summary>
    private static async Task<ServiceResult> EnsureStaffAsync(AppDbContext db, int staffId)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == staffId);
        if (user is null || !user.IsActive || (user.Role != UserRole.Staff && user.Role != UserRole.Admin))
            return ServiceResult.Fail("Bu işlem için aktif bir personel hesabı gereklidir.");

        return ServiceResult.Ok();
    }

    /// <summary>Teslim/iade formundaki kilometre ve hasar açıklaması alanlarını doğrular.</summary>
    private static ServiceResult ValidateHandoverInputs(int mileage, bool hasDamage, string? damageNotes)
    {
        if (mileage < 0)
            return ServiceResult.Fail("Kilometre negatif olamaz.");

        if (hasDamage && string.IsNullOrWhiteSpace(damageNotes))
            return ServiceResult.Fail("Hasar işaretlendiğinde hasar açıklaması boş bırakılamaz.");

        return ServiceResult.Ok();
    }

    private static bool ContainsTr(string? source, string term)
    {
        return !string.IsNullOrEmpty(source) &&
               TrCulture.CompareInfo.IndexOf(source, term, CompareOptions.IgnoreCase) >= 0;
    }
}
