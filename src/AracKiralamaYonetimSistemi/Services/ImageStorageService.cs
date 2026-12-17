using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Araç fotoğraflarının yerel veri klasörüne taşınabilir biçimde kopyalanmasını ve güvenli yüklenmesini yönetir.
/// </summary>
public static class ImageStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".bmp"
    };

    /// <summary>Kullanıcı tarafından yüklenen araç fotoğraflarının saklandığı yerel klasör yolunu döndürür.</summary>
    public static string ImagesDirectory
    {
        get
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "Data", "Images");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    /// <summary>Seçilen görsel dosyasını yerel Data/Images klasörüne kopyalar ve göreceli yolunu döndürür.</summary>
    public static string? SaveVehicleImage(string? sourceFilePath)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            return null;

        var extension = Path.GetExtension(sourceFilePath);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            return null;

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var destinationPath = Path.Combine(ImagesDirectory, fileName);
        File.Copy(sourceFilePath, destinationPath, overwrite: true);

        return Path.Combine("Images", fileName).Replace('\\', '/');
    }

    /// <summary>Hem gömülü Avalonia kaynaklarını (avares://) hem de yerel Data/Images dosyalarını güvenli biçimde Bitmap olarak yükler.</summary>
    public static Bitmap? LoadBitmap(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return null;

        try
        {
            if (imagePath.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
            {
                using var assetStream = AssetLoader.Open(new Uri(imagePath));
                return new Bitmap(assetStream);
            }

            var fullPath = Path.IsPathRooted(imagePath)
                ? imagePath
                : Path.Combine(AppContext.BaseDirectory, "Data", imagePath);

            if (!File.Exists(fullPath))
                return null;

            // Dosyayı kilitlemeden bellek üzerinden güvenli okuma
            using var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return new Bitmap(fileStream);
        }
        catch (Exception)
        {
            return null;
        }
    }
}