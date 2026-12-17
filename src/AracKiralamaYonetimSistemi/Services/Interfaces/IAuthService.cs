using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Services.Interfaces;

/// <summary>
/// Kullanıcı girişi ve yeni müşteri kaydı (doğrulama ve parola hashleme dahil) işlemlerini tanımlar.
/// </summary>
public interface IAuthService
{
    /// <summary>E-posta ve parola doğrulayarak aktif kullanıcının oturum açmasını sağlar.</summary>
    Task<ServiceResult<User>> LoginAsync(string email, string password);

    /// <summary>Zorunlu alan ve parola güçlülüğü kontrolleriyle yeni müşteri hesabı oluşturur.</summary>
    Task<ServiceResult<User>> RegisterCustomerAsync(string fullName, string email, string password, string phone);
}