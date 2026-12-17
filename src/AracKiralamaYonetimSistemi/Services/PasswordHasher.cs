using System;
using System.Security.Cryptography;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Parolaları .NET 8 yerleşik PBKDF2-SHA256 algoritması ve rastgele tuz (salt) ile güvenli biçimde hash'ler ve doğrular.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    /// <summary>Düz metin parolayı tuzlanmış PBKDF2 hash formatına (salt:hash) dönüştürür.</summary>
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    /// <summary>Girilen parolanın veritabanındaki kayıtlı hash ile eşleşip eşleşmediğini sabit zamanlı karşılaştırır.</summary>
    public static bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2)
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[0]);
            var expectedHash = Convert.FromBase64String(parts[1]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}