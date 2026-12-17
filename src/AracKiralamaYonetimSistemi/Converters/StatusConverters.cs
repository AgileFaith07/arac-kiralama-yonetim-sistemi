using Avalonia.Data.Converters;
using Avalonia.Media;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Converters;

/// <summary>
/// Kiralama, araç ve kullanıcı rolü enum değerlerini Türkçe rozet metinlerine ve anlamsal renklere dönüştürür.
/// </summary>
public static class StatusConverters
{
    /// <summary>Kiralama durumunu kullanıcı dostu Türkçe etikete çevirir.</summary>
    public static readonly IValueConverter RentalStatusText =
        new FuncValueConverter<RentalStatus, string>(status => status switch
        {
            RentalStatus.Pending => "Beklemede",
            RentalStatus.Approved => "Onaylandı",
            RentalStatus.Rented => "Kiralandı",
            RentalStatus.Returned => "İade Edildi",
            RentalStatus.Rejected => "Reddedildi",
            RentalStatus.Cancelled => "İptal Edildi",
            _ => status.ToString()
        });

    /// <summary>Kiralama durumuna karşılık gelen anlamsal rozet arka plan rengini döndürür.</summary>
    public static readonly IValueConverter RentalStatusBrush =
        new FuncValueConverter<RentalStatus, IBrush>(status => status switch
        {
            RentalStatus.Pending => SolidColorBrush.Parse("#D97706"),
            RentalStatus.Approved => SolidColorBrush.Parse("#2563EB"),
            RentalStatus.Rented => SolidColorBrush.Parse("#16A34A"),
            RentalStatus.Returned => SolidColorBrush.Parse("#475569"),
            RentalStatus.Rejected => SolidColorBrush.Parse("#DC2626"),
            RentalStatus.Cancelled => SolidColorBrush.Parse("#64748B"),
            _ => SolidColorBrush.Parse("#475569")
        });

    /// <summary>Araç müsaitlik / bakım durumunu Türkçe etikete çevirir.</summary>
    public static readonly IValueConverter VehicleStatusText =
        new FuncValueConverter<VehicleStatus, string>(status => status switch
        {
            VehicleStatus.Available => "Müsait",
            VehicleStatus.Maintenance => "Bakımda",
            VehicleStatus.Inactive => "Pasif",
            _ => status.ToString()
        });

    /// <summary>Araç durumuna karşılık gelen anlamsal rozet rengini döndürür.</summary>
    public static readonly IValueConverter VehicleStatusBrush =
        new FuncValueConverter<VehicleStatus, IBrush>(status => status switch
        {
            VehicleStatus.Available => SolidColorBrush.Parse("#16A34A"),
            VehicleStatus.Maintenance => SolidColorBrush.Parse("#D97706"),
            VehicleStatus.Inactive => SolidColorBrush.Parse("#64748B"),
            _ => SolidColorBrush.Parse("#475569")
        });

    /// <summary>Kullanıcı rolünü Türkçe gösterim adına çevirir.</summary>
    public static readonly IValueConverter UserRoleText =
        new FuncValueConverter<UserRole, string>(role => role switch
        {
            UserRole.Customer => "Müşteri",
            UserRole.Staff => "Personel",
            UserRole.Admin => "Yönetici",
            _ => role.ToString()
        });
}