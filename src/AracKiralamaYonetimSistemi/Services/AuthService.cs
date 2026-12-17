using System;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services.Interfaces;
using AracKiralamaYonetimSistemi.Validators;
using Microsoft.EntityFrameworkCore;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// SQLite veritabanı üzerinden kullanıcı girişi ve yeni müşteri kaydı işlemlerini gerçekleştirir.
/// </summary>
public class AuthService : IAuthService
{
    /// <summary>E-posta ve parolayı doğrulayarak aktif kullanıcının giriş yapmasını sağlar.</summary>
    public async Task<ServiceResult<User>> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email))
            return ServiceResult<User>.Fail("E-posta alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(password))
            return ServiceResult<User>.Fail("Parola alanı boş bırakılamaz.");

        var normalizedEmail = email.Trim().ToLowerInvariant();

        try
        {
            await using var db = new AppDbContext();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
                return ServiceResult<User>.Fail("E-posta adresi veya parola hatalı.");

            if (!user.IsActive)
                return ServiceResult<User>.Fail("Bu kullanıcı hesabı pasif durumdadır. Yönetici ile iletişime geçiniz.");

            return ServiceResult<User>.Ok(user, "Giriş başarılı.");
        }
        catch (Exception)
        {
            return ServiceResult<User>.Fail("Giriş işlemi sırasında beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    /// <summary>Tüm veri doğrulamalarını geçtikten sonra yeni müşteri hesabını veritabanına kaydeder.</summary>
    public async Task<ServiceResult<User>> RegisterCustomerAsync(string fullName, string email, string password, string phone)
    {
        var validation = ValidationHelper.ValidateUserRegistration(fullName, email, password, phone);
        if (!validation.IsSuccess)
            return ServiceResult<User>.Fail(validation.Message);

        var normalizedEmail = email.Trim().ToLowerInvariant();

        try
        {
            await using var db = new AppDbContext();
            var exists = await db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            if (exists)
                return ServiceResult<User>.Fail("Bu e-posta adresi zaten sisteme kayıtlıdır.");

            var user = new User
            {
                FullName = fullName.Trim(),
                Email = normalizedEmail,
                PasswordHash = PasswordHasher.Hash(password),
                Phone = phone.Trim(),
                Role = UserRole.Customer,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return ServiceResult<User>.Ok(user, "Kayıt başarıyla tamamlandı. Giriş yapabilirsiniz.");
        }
        catch (Exception)
        {
            return ServiceResult<User>.Fail("Kayıt işlemi sırasında beklenmeyen bir veritabanı hatası oluştu.");
        }
    }
}