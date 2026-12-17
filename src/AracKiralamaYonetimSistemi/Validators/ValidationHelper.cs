using System;
using System.Linq;
using System.Text.RegularExpressions;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.Validators;

/// <summary>
/// Kullanıcı kaydı, parola güçlülüğü, e-posta, telefon ve araç formları için merkezi veri doğrulama kurallarını sağlar.
/// </summary>
public static class ValidationHelper
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Kayıt formundaki zorunlu alanları, e-posta biçimini, telefon numarasını ve parola güçlülüğünü doğrular.</summary>
    public static ServiceResult ValidateUserRegistration(string? fullName, string? email, string? password, string? phone)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return ServiceResult.Fail("Ad-soyad alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(email))
            return ServiceResult.Fail("E-posta alanı boş bırakılamaz.");

        if (!IsValidEmail(email))
            return ServiceResult.Fail("Geçerli bir e-posta adresi giriniz.");

        if (string.IsNullOrWhiteSpace(password))
            return ServiceResult.Fail("Parola alanı boş bırakılamaz.");

        var passwordResult = ValidatePasswordStrength(password);
        if (!passwordResult.IsSuccess)
            return passwordResult;

        if (string.IsNullOrWhiteSpace(phone))
            return ServiceResult.Fail("Telefon alanı boş bırakılamaz.");

        var digitsOnly = new string(phone.Where(char.IsDigit).ToArray());
        if (digitsOnly.Length < 10 || digitsOnly.Length > 15)
            return ServiceResult.Fail("Geçerli bir telefon numarası giriniz (en az 10 rakam).");

        return ServiceResult.Ok();
    }

    /// <summary>E-posta adresinin temel biçim kurallarına uyduğunu kontrol eder.</summary>
    public static bool IsValidEmail(string? email)
    {
        return !string.IsNullOrWhiteSpace(email) && EmailRegex.IsMatch(email.Trim());
    }

    /// <summary>Parolanın en az 8 karakter, 1 büyük harf, 1 küçük harf ve 1 rakam içerdiğini doğrular.</summary>
    public static ServiceResult ValidatePasswordStrength(string? password)
    {
        if (string.IsNullOrEmpty(password) ||
            password.Length < 8 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            return ServiceResult.Fail(
                "Parola en az 8 karakter olmalı ve bir büyük harf, bir küçük harf ile bir sayı içermelidir.");
        }

        return ServiceResult.Ok();
    }

    /// <summary>Araç ekleme/düzenleme formundaki zorunlu alanları, model yılını, kilometreyi ve pozitif günlük ücreti doğrular.</summary>
    public static ServiceResult ValidateVehicle(
        string? plateNumber,
        string? brand,
        string? model,
        int year,
        string? category,
        string? fuelType,
        string? transmission,
        int mileage,
        decimal dailyRate)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
            return ServiceResult.Fail("Plaka alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(brand))
            return ServiceResult.Fail("Marka alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(model))
            return ServiceResult.Fail("Model alanı boş bırakılamaz.");

        var maxYear = DateTime.Now.Year + 1;
        if (year < 1990 || year > maxYear)
            return ServiceResult.Fail($"Model yılı 1990 ile {maxYear} arasında olmalıdır.");

        if (string.IsNullOrWhiteSpace(category))
            return ServiceResult.Fail("Kategori alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(fuelType))
            return ServiceResult.Fail("Yakıt türü boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(transmission))
            return ServiceResult.Fail("Vites türü boş bırakılamaz.");

        if (mileage < 0)
            return ServiceResult.Fail("Kilometre negatif olamaz.");

        if (dailyRate <= 0)
            return ServiceResult.Fail("Günlük ücret sıfırdan büyük olmalıdır.");

        return ServiceResult.Ok();
    }
}