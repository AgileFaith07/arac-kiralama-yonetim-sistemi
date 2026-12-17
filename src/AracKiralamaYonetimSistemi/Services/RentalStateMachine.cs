using System.Collections.Generic;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Kiralama talebinin izin verilen durum geçişlerini tanımlar ve geçersiz geçişleri açıklayıcı mesajla engeller.
/// </summary>
public static class RentalStateMachine
{
    private static readonly Dictionary<RentalStatus, RentalStatus[]> AllowedTransitions = new()
    {
        [RentalStatus.Pending] = new[] { RentalStatus.Approved, RentalStatus.Rejected, RentalStatus.Cancelled },
        [RentalStatus.Approved] = new[] { RentalStatus.Rented },
        [RentalStatus.Rented] = new[] { RentalStatus.Returned },
        [RentalStatus.Returned] = System.Array.Empty<RentalStatus>(),
        [RentalStatus.Rejected] = System.Array.Empty<RentalStatus>(),
        [RentalStatus.Cancelled] = System.Array.Empty<RentalStatus>()
    };

    /// <summary>Mevcut durumdan hedef duruma geçişin yaşam döngüsü kurallarına uygun olup olmadığını döndürür.</summary>
    public static bool CanTransition(RentalStatus from, RentalStatus to)
    {
        return AllowedTransitions.TryGetValue(from, out var targets) && System.Array.IndexOf(targets, to) >= 0;
    }

    /// <summary>Geçiş geçersizse kullanıcıya gösterilecek Türkçe hata mesajıyla başarısız sonuç döndürür.</summary>
    public static ServiceResult ValidateTransition(RentalStatus from, RentalStatus to)
    {
        if (CanTransition(from, to))
            return ServiceResult.Ok();

        return ServiceResult.Fail(
            $"Geçersiz durum geçişi: '{ToDisplayText(from)}' durumundaki talep '{ToDisplayText(to)}' durumuna alınamaz.");
    }

    /// <summary>Kiralama durumunu ekranlarda ve mesajlarda kullanılan Türkçe karşılığına çevirir.</summary>
    public static string ToDisplayText(RentalStatus status) => status switch
    {
        RentalStatus.Pending => "Beklemede",
        RentalStatus.Approved => "Onaylandı",
        RentalStatus.Rented => "Kiralandı",
        RentalStatus.Returned => "İade Edildi",
        RentalStatus.Rejected => "Reddedildi",
        RentalStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };
}
