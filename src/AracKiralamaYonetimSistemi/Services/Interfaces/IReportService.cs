using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Services.Interfaces;

/// <summary>
/// Yönetici rapor ekranı için dönemsel filtre seçeneklerini belirtir.
/// </summary>
public enum ReportPeriod
{
    Daily,
    Weekly,
    Monthly,
    AllTime
}

public record TopVehicleStatDto(int VehicleId, string VehicleName, string PlateNumber, int RentalCount, decimal TotalRevenue);

public record CategoryStatDto(string Category, int RentalCount, decimal TotalRevenue);

/// <summary>Rapor grafiğindeki tek bir zaman dilimini (gün veya ay) talep sayısı ve tamamlanan gelirle temsil eder.</summary>
public record TimelinePointDto(string Label, int RequestCount, int CompletedCount, decimal Revenue);

/// <summary>Seçilen dönemde oluşturulan taleplerin durumlara göre dağılımını taşır.</summary>
public record StatusCountDto(RentalStatus Status, string StatusText, int Count);

/// <summary>
/// Personel günlük işlem özeti ekranındaki 4 listeyi (teslim edilen, iade edilen, beklenen, geciken) taşır.
/// </summary>
public class DailySummaryDto
{
    public List<Rental> DeliveredToday { get; set; } = new();
    public List<Rental> ReturnedToday { get; set; } = new();
    public List<Rental> PendingDelivery { get; set; } = new();
    public List<Rental> OverdueRentals { get; set; } = new();
}

/// <summary>
/// Yönetici rapor ve analiz ekranındaki KPI, gelir, en çok kiralanan araç/kategori ve gecikme verilerini taşır.
/// </summary>
public class ReportSummaryDto
{
    public int TotalRentals { get; set; }
    public int CompletedRentals { get; set; }
    public int ActiveRentals { get; set; }
    public int OverdueCount { get; set; }
    public decimal TotalCompletedRevenue { get; set; }
    public decimal TotalLateFeeRevenue { get; set; }
    public List<TopVehicleStatDto> TopVehicles { get; set; } = new();
    public List<CategoryStatDto> TopCategories { get; set; } = new();
    public List<Rental> OverdueRentals { get; set; } = new();

    public DateTime? RangeStart { get; set; }
    public DateTime RangeEnd { get; set; }
    public string PeriodLabel { get; set; } = string.Empty;
    public string TimelineLabel { get; set; } = string.Empty;
    public List<TimelinePointDto> Timeline { get; set; } = new();
    public List<StatusCountDto> StatusBreakdown { get; set; } = new();
}

/// <summary>
/// Personel günlük işlem özeti ve yönetici dönemsel istatistik/gelir raporlarını hesaplar.
/// </summary>
public interface IReportService
{
    /// <summary>Belirtilen gün için teslim edilen, iade edilen, teslimi beklenen ve iadesi geciken araçları getirir.</summary>
    Task<DailySummaryDto> GetDailySummaryAsync(DateTime? date = null);

    /// <summary>Günlük, haftalık, aylık veya tüm zamanlar için kiralama istatistikleri ile gelir raporunu üretir.</summary>
    Task<ReportSummaryDto> GetReportAsync(ReportPeriod period, DateTime? referenceDate = null);
}