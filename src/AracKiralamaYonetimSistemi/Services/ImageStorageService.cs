using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Araç fotoğraflarının yerel veri klasörüne taşınabilir biçimde kopyalanmasını ve önbellekli/hızlı yüklenmesini yönetir.
/// </summary>
public static class ImageStorageService
{
    private static readonly ConcurrentDictionary<string, Bitmap?> BitmapCache = new(StringComparer.OrdinalIgnoreCase);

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

    /// <summary>Görseli yalnızca bir kez optimize genişlikte decode edip önbellekten döndürür (akıcı liste kaydırması için).</summary>
    public static Bitmap? LoadBitmap(string? imagePath, int decodeWidth = 480)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return null;

        var cacheKey = $"{imagePath}|{decodeWidth}";
        return BitmapCache.GetOrAdd(cacheKey, _ => LoadBitmapUncached(imagePath, decodeWidth));
    }

    private static Bitmap? LoadBitmapUncached(string imagePath, int decodeWidth)
    {
        try
        {
            if (imagePath.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
            {
                using var assetStream = AssetLoader.Open(new Uri(imagePath));
                return Bitmap.DecodeToWidth(assetStream, decodeWidth);
            }

            var fullPath = Path.IsPathRooted(imagePath)
                ? imagePath
                : Path.Combine(AppContext.BaseDirectory, "Data", imagePath);

            if (!File.Exists(fullPath))
                return null;

            using var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Bitmap.DecodeToWidth(fileStream, decodeWidth);
        }
        catch (Exception)
        {
            return null;
        }
    }
}