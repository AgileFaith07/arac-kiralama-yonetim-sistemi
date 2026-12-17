using System.Collections.Generic;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Services.Interfaces;

/// <summary>
/// Yönetici rolünün personel ekleme/kaldırma, müşteri listeleme ve rol atama işlemlerini tanımlar.
/// </summary>
public interface IUserManagementService
{
    Task<List<User>> GetAllUsersAsync(UserRole? roleFilter = null, string? searchText = null);

    /// <summary>Zorunlu alan ve parola kurallarıyla yeni araç kiralama personeli hesabı oluşturur.</summary>
    Task<ServiceResult<User>> AddStaffAsync(string fullName, string email, string password, string phone);

    /// <summary>Personel hesabını kaldırır veya geçmiş kaydı varsa pasifleştirir (yöneticinin kendini silmesi engellenir).</summary>
    Task<ServiceResult> RemoveOrDeactivateStaffAsync(int userId, int currentAdminId);

    /// <summary>Kullanıcı rolünü günceller (yöneticinin kendi rolünü düşürmesi engellenir).</summary>
    Task<ServiceResult> AssignRoleAsync(int userId, UserRole newRole, int currentAdminId);

    /// <summary>Pasifleştirilmiş bir kullanıcı hesabını yeniden aktif hale getirir (yanlışlıkla pasifleştirmeyi geri alma).</summary>
    Task<ServiceResult> ReactivateUserAsync(int userId, int currentAdminId);
}