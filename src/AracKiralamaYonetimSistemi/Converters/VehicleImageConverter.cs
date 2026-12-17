using System;
using System.Globalization;
using Avalonia.Data.Converters;
using AracKiralamaYonetimSistemi.Services;

namespace AracKiralamaYonetimSistemi.Converters;

/// <summary>
/// Veritabanındaki göreceli araç fotoğraf yolunu Avalonia Image kontrolü için Bitmap nesnesine dönüştürür.
/// </summary>
public class VehicleImageConverter : IValueConverter
{
    public static readonly VehicleImageConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return ImageStorageService.LoadBitmap(value as string);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}