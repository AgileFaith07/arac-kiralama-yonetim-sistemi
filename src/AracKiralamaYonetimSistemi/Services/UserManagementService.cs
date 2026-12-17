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
/// Yöneticinin personel ekleme/kaldırma, kullanıcı listeleme ve rol atama işlemlerini;
/// kendi hesabını ve son yöneticiyi koruyan kurallarla yürütür.
/// </summary>
public class UserManagementService : IUserManagementService
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    /// <summary>Kullanıcıları isteğe bağlı rol filtresi ve ad/e-posta/telefon aramasıyla listeler.</summary>
    public async Task<List<User>> GetAllUsersAsync(UserRole? roleFilter = null, string? searchText = null)
    {
        try
        {
            await using var db = new AppDbContext();
            var query = db.Users.AsNoTracking().AsQueryable();

            if (roleFilter.HasValue)
                query = query.Where(u => u.Role == roleFilter.Value);

            var users = await query
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            if (string.IsNullOrWhiteSpace(searchText))
                return users;

            var term = searchText.Trim();
            return users.Where(u =>
                    ContainsTr(u.FullName, term) ||
                    ContainsTr(u.Email, term) ||
                    ContainsTr(u.Phone, term))
                .ToList();
        }
        catch (Exception)
        {
            return new List<User>();
        }
    }

    /// <summary>Kayıt ekranıyla aynı doğrulama kurallarını uygulayarak yeni personel hesabı oluşturur.</summary>
    public async Task<ServiceResult<User>> AddStaffAsync(string fullName, string email, string password, string phone)
    {
        var validation = ValidationHelper.ValidateUserRegistration(fullName, email, password, phone);
        if (!validation.IsSuccess)
            return ServiceResult<User>.Fail(validation.Message);

        var normalizedEmail = email.Trim().ToLowerInvariant();

        try
        {
            await using var db = new AppDbContext();
            if (await db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
                return ServiceResult<User>.Fail("Bu e-posta adresi zaten sisteme kayıtlıdır.");

            var staff = new User
            {
                FullName = fullName.Trim(),
                Email = normalizedEmail,
                PasswordHash = PasswordHasher.Hash(password),
                Phone = phone.Trim(),
                Role = UserRole.Staff,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            db.Users.Add(staff);
            await db.SaveChangesAsync();

            return ServiceResult<User>.Ok(staff, $"{staff.FullName} personel olarak eklendi.");
        }
        catch (Exception)
        {
            return ServiceResult<User>.Fail("Personel eklenirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>İşlem geçmişi olmayan personeli siler; teslim/onay kaydı varsa veri bütünlüğü için pasifleştirir.</summary>
    public async Task<ServiceResult> RemoveOrDeactivateStaffAsync(int userId, int currentAdminId)
    {
        try
        {
            await using var db = new AppDbContext();
            var adminCheck = await EnsureAdminAsync(db, currentAdminId);
            if (!adminCheck.IsSuccess)
                return adminCheck;

            if (userId == currentAdminId)
                return ServiceResult.Fail("Kendi hesabınızı kaldıramazsınız.");

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                return ServiceResult.Fail("Kullanıcı bulunamadı.");

            if (user.Role != UserRole.Staff)
                return ServiceResult.Fail("Yalnızca personel hesapları kaldırılabilir. Diğer kullanıcılar için rol atamasını kullanınız.");

            if (!user.IsActive)
                return ServiceResult.Fail("Bu personel hesabı zaten pasif durumdadır.");

            var hasHistory =
                await db.RentalHandovers.AnyAsync(h => h.StaffId == userId) ||
                await db.Rentals.AnyAsync(r => r.ApprovedByStaffId == userId);

            if (hasHistory)
            {
                user.IsActive = false;
                await db.SaveChangesAsync();
                return ServiceResult.Ok($"{user.FullName} adlı personelin geçmiş işlem kayıtları bulunduğu için hesabı silinmeyip pasifleştirildi.");
            }

            db.Users.Remove(user);
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"{user.FullName} adlı personel sistemden kaldırıldı.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Personel kaldırılırken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Kullanıcının rolünü günceller; yöneticinin kendi rolünü değiştirmesini ve son yöneticinin düşürülmesini engeller.</summary>
    public async Task<ServiceResult> AssignRoleAsync(int userId, UserRole newRole, int currentAdminId)
    {
        try
        {
            await using var db = new AppDbContext();
            var adminCheck = await EnsureAdminAsync(db, currentAdminId);
            if (!adminCheck.IsSuccess)
                return adminCheck;

            if (userId == currentAdminId)
                return ServiceResult.Fail("Kendi rolünüzü değiştiremezsiniz; yetkiniz başka bir yönetici tarafından güncellenmelidir.");

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                return ServiceResult.Fail("Kullanıcı bulunamadı.");

            if (user.Role == newRole)
                return ServiceResult.Fail($"{user.FullName} zaten '{ToDisplayText(newRole)}' rolüne sahiptir.");

            if (user.Role == UserRole.Admin)
            {
                var otherActiveAdmins = await db.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive && u.Id != userId);
                if (otherActiveAdmins == 0)
                    return ServiceResult.Fail("Sistemde en az bir aktif yönetici kalmalıdır.");
            }

            if (user.Role == UserRole.Customer)
            {
                var hasOpenRental = await db.Rentals.AnyAsync(r =>
                    r.CustomerId == userId &&
                    (r.Status == RentalStatus.Pending || r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented));

                if (hasOpenRental)
                    return ServiceResult.Fail("Beklemede, onaylı veya aktif kiralaması bulunan müşterinin rolü değiştirilemez.");
            }

            var oldRole = user.Role;
            user.Role = newRole;
            await db.SaveChangesAsync();

            return ServiceResult.Ok($"{user.FullName} kullanıcısının rolü '{ToDisplayText(oldRole)}' → '{ToDisplayText(newRole)}' olarak güncellendi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Rol atanırken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Pasif durumdaki kullanıcı hesabını yeniden giriş yapabilir hale getirir.</summary>
    public async Task<ServiceResult> ReactivateUserAsync(int userId, int currentAdminId)
    {
        try
        {
            await using var db = new AppDbContext();
            var adminCheck = await EnsureAdminAsync(db, currentAdminId);
            if (!adminCheck.IsSuccess)
                return adminCheck;

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                return ServiceResult.Fail("Kullanıcı bulunamadı.");

            if (user.IsActive)
                return ServiceResult.Fail($"{user.FullName} adlı kullanıcının hesabı zaten aktiftir.");

            user.IsActive = true;
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"{user.FullName} adlı kullanıcının hesabı yeniden aktifleştirildi.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail("Hesap aktifleştirilirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Kullanıcı rolünü Türkçe gösterim adına çevirir.</summary>
    public static string ToDisplayText(UserRole role) => role switch
    {
        UserRole.Customer => "Müşteri",
        UserRole.Staff => "Personel",
        UserRole.Admin => "Yönetici",
        _ => role.ToString()
    };

    /// <summary>İşlemi yapan kullanıcının aktif yönetici olduğunu doğrular.</summary>
    private static async Task<ServiceResult> EnsureAdminAsync(AppDbContext db, int adminId)
    {
        var admin = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == adminId);
        if (admin is null || !admin.IsActive || admin.Role != UserRole.Admin)
            return ServiceResult.Fail("Bu işlem için yönetici yetkisi gereklidir.");

        return ServiceResult.Ok();
    }

    private static bool ContainsTr(string? source, string term)
    {
        return !string.IsNullOrEmpty(source) &&
               TrCulture.CompareInfo.IndexOf(source, term, CompareOptions.IgnoreCase) >= 0;
    }
}
