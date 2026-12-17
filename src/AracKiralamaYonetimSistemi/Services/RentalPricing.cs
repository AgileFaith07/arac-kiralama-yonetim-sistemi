using System;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Kiralama süresi, toplam ücret ve gecikme ücreti hesaplarını tek bir yerde toplar (bitiş günü hariç, rezervasyon anındaki günlük ücretle).
/// </summary>
public static class RentalPricing
{
    /// <summary>Bitiş günü hariç olmak üzere iki tarih arasındaki kiralama gün sayısını döndürür.</summary>
    public static int CalculateRentalDays(DateTime startDate, DateTime endDate)
    {
        var days = (endDate.Date - startDate.Date).Days;
        return days < 0 ? 0 : days;
    }

    /// <summary>Toplam ücreti gün sayısı ile rezervasyon anında kaydedilen günlük ücretin çarpımı olarak hesaplar.</summary>
    public static decimal CalculateTotalPrice(int rentalDays, decimal dailyRateSnapshot)
    {
        return rentalDays * dailyRateSnapshot;
    }

    /// <summary>Planlanan iade tarihinden sonra geçen gün sayısını hesaplar; zamanında iadede 0 döner.</summary>
    public static int CalculateOverdueDays(DateTime plannedEndDate, DateTime actualReturnDate)
    {
        var days = (actualReturnDate.Date - plannedEndDate.Date).Days;
        return days > 0 ? days : 0;
    }

    /// <summary>Gecikme ücretini geciken gün sayısı ile rezervasyon günlük ücretinin çarpımı olarak hesaplar.</summary>
    public static decimal CalculateLateFee(DateTime plannedEndDate, DateTime actualReturnDate, decimal dailyRateSnapshot)
    {
        return CalculateOverdueDays(plannedEndDate, actualReturnDate) * dailyRateSnapshot;
    }
}
