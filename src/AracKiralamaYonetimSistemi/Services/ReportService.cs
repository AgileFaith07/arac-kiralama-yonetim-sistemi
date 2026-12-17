using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AracKiralamaYonetimSistemi.Data;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Personelin günlük işlem özetini ve yöneticinin dönemsel kiralama sayısı, gelir, en çok kiralanan araç/kategori
/// ve gecikmiş iade raporlarını veritabanındaki kiralama ve teslim/iade kayıtlarından hesaplar.
/// </summary>
public class ReportService : IReportService
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    /// <summary>Seçilen günde teslim edilen, iade edilen, teslimi beklenen ve iadesi geciken kiralamaları ayrı listeler halinde döndürür.</summary>
    public async Task<DailySummaryDto> GetDailySummaryAsync(DateTime? date = null)
    {
        var day = (date ?? DateTime.Today).Date;
        var nextDay = day.AddDays(1);

        var rentals = await LoadRentalsAsync();
        bool OnDay(DateTime value) => value >= day && value < nextDay;

        return new DailySummaryDto
        {
            DeliveredToday = rentals
                .Where(r => r.Handovers.Any(h => h.HandoverType == HandoverType.Pickup && OnDay(h.HandoverDate)))
                .OrderBy(r => GetHandoverDate(r, HandoverType.Pickup))
                .ToList(),

            ReturnedToday = rentals
                .Where(r => r.Handovers.Any(h => h.HandoverType == HandoverType.Return && OnDay(h.HandoverDate)))
                .OrderBy(r => GetHandoverDate(r, HandoverType.Return))
                .ToList(),

            // Onaylanmış, başlangıç günü gelmiş (veya geçmiş) ancak henüz teslim edilmemiş kiralamalar
            PendingDelivery = rentals
                .Where(r => r.Status == RentalStatus.Approved && r.StartDate.Date <= day)
                .OrderBy(r => r.StartDate)
                .ToList(),

            // Planlanan iade günü geçtiği halde araç hâlâ müşteride olan aktif kiralamalar
            OverdueRentals = rentals
                .Where(r => r.Status == RentalStatus.Rented && r.EndDate.Date < day)
                .OrderBy(r => r.EndDate)
                .ToList()
        };
    }

    /// <summary>Günlük, haftalık (son 7 gün), aylık (son 30 gün) veya tüm zamanlar için KPI, gelir, sıralama ve grafik verilerini üretir.</summary>
    public async Task<ReportSummaryDto> GetReportAsync(ReportPeriod period, DateTime? referenceDate = null)
    {
        var refDay = (referenceDate ?? DateTime.Today).Date;
        var rangeEnd = refDay.AddDays(1);
        DateTime? rangeStart = period switch
        {
            ReportPeriod.Daily => refDay,
            ReportPeriod.Weekly => refDay.AddDays(-6),
            ReportPeriod.Monthly => refDay.AddDays(-29),
            _ => null
        };

        bool InRange(DateTime value) => (!rangeStart.HasValue || value >= rangeStart.Value) && value < rangeEnd;

        var rentals = await LoadRentalsAsync();

        // Dönem içinde oluşturulan tüm talepler (durum dağılımı ve talep sayısı için)
        var periodRequests = rentals.Where(r => InRange(r.CreatedAt)).ToList();

        // Dönem içinde iade alınarak tamamlanan kiralamalar (gelir için)
        var completed = rentals
            .Where(r => r.Status == RentalStatus.Returned && InRange(GetCompletionDate(r)))
            .ToList();

        // Dönem içinde teslim edilerek gerçekleşen kiralamalar (en çok kiralanan araç/kategori için)
        var realized = rentals
            .Where(r => (r.Status == RentalStatus.Rented || r.Status == RentalStatus.Returned) && InRange(GetPickupDate(r)))
            .ToList();

        var overdue = rentals.Where(r => r.IsOverdue).OrderBy(r => r.EndDate).ToList();

        return new ReportSummaryDto
        {
            TotalRentals = periodRequests.Count,
            CompletedRentals = completed.Count,
            ActiveRentals = rentals.Count(r => r.Status == RentalStatus.Rented),
            OverdueCount = overdue.Count,
            TotalCompletedRevenue = completed.Sum(r => r.TotalPrice),
            TotalLateFeeRevenue = completed.Sum(r => r.LateFee),

            TopVehicles = realized
                .GroupBy(r => r.VehicleId)
                .Select(g => new TopVehicleStatDto(
                    g.Key,
                    g.First().Vehicle?.DisplayName ?? $"Araç #{g.Key}",
                    g.First().Vehicle?.PlateNumber ?? string.Empty,
                    g.Count(),
                    g.Sum(r => r.TotalPrice + r.LateFee)))
                .OrderByDescending(v => v.RentalCount)
                .ThenByDescending(v => v.TotalRevenue)
                .Take(5)
                .ToList(),

            TopCategories = realized
                .GroupBy(r => r.Vehicle?.Category ?? "Diğer")
                .Select(g => new CategoryStatDto(g.Key, g.Count(), g.Sum(r => r.TotalPrice + r.LateFee)))
                .OrderByDescending(c => c.RentalCount)
                .ThenByDescending(c => c.TotalRevenue)
                .ToList(),

            OverdueRentals = overdue,

            RangeStart = rangeStart,
            RangeEnd = refDay,
            PeriodLabel = BuildPeriodLabel(period, rangeStart, refDay),
            Timeline = BuildTimeline(period, refDay, rentals, out var timelineLabel),
            TimelineLabel = timelineLabel,
            StatusBreakdown = periodRequests
                .GroupBy(r => r.Status)
                .OrderBy(g => g.Key)
                .Select(g => new StatusCountDto(g.Key, RentalStateMachine.ToDisplayText(g.Key), g.Count()))
                .ToList()
        };
    }

    /// <summary>Grafik için günlük/haftalık görünümde son 7 günü, aylıkta son 30 günü, tüm zamanlarda son 12 ayı dilimlere ayırır.</summary>
    private static List<TimelinePointDto> BuildTimeline(ReportPeriod period, DateTime refDay, List<Rental> rentals, out string label)
    {
        var points = new List<TimelinePointDto>();

        if (period == ReportPeriod.AllTime)
        {
            label = "Son 12 ay";
            var firstMonth = new DateTime(refDay.Year, refDay.Month, 1).AddMonths(-11);
            for (var i = 0; i < 12; i++)
            {
                var monthStart = firstMonth.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1);
                points.Add(BuildPoint(monthStart.ToString("MMM yy", TrCulture), monthStart, monthEnd, rentals));
            }

            return points;
        }

        var dayCount = period == ReportPeriod.Monthly ? 30 : 7;
        label = period == ReportPeriod.Monthly ? "Son 30 gün" : "Son 7 gün";
        var firstDay = refDay.AddDays(-(dayCount - 1));
        for (var i = 0; i < dayCount; i++)
        {
            var dayStart = firstDay.AddDays(i);
            points.Add(BuildPoint(dayStart.ToString("dd.MM", TrCulture), dayStart, dayStart.AddDays(1), rentals));
        }

        return points;
    }

    private static TimelinePointDto BuildPoint(string label, DateTime from, DateTime to, List<Rental> rentals)
    {
        bool Between(DateTime value) => value >= from && value < to;

        var completed = rentals.Where(r => r.Status == RentalStatus.Returned && Between(GetCompletionDate(r))).ToList();
        return new TimelinePointDto(
            label,
            rentals.Count(r => Between(r.CreatedAt)),
            completed.Count,
            completed.Sum(r => r.TotalPrice + r.LateFee));
    }

    private static string BuildPeriodLabel(ReportPeriod period, DateTime? start, DateTime end) => period switch
    {
        ReportPeriod.Daily => $"Günlük · {end:dd MMMM yyyy}",
        ReportPeriod.Weekly => $"Haftalık · {start:dd.MM.yyyy} – {end:dd.MM.yyyy} (son 7 gün)",
        ReportPeriod.Monthly => $"Aylık · {start:dd.MM.yyyy} – {end:dd.MM.yyyy} (son 30 gün)",
        _ => "Tüm Zamanlar"
    };

    /// <summary>Kiralamanın tamamlanma (iade) anını; iade kaydı yoksa son güncelleme zamanını döndürür.</summary>
    private static DateTime GetCompletionDate(Rental rental) =>
        GetHandoverDate(rental, HandoverType.Return) ?? rental.UpdatedAt;

    /// <summary>Kiralamanın teslim anını; teslim kaydı yoksa planlanan başlangıç tarihini döndürür.</summary>
    private static DateTime GetPickupDate(Rental rental) =>
        GetHandoverDate(rental, HandoverType.Pickup) ?? rental.StartDate;

    private static DateTime? GetHandoverDate(Rental rental, HandoverType type) =>
        rental.Handovers
            .Where(h => h.HandoverType == type)
            .OrderByDescending(h => h.HandoverDate)
            .Select(h => (DateTime?)h.HandoverDate)
            .FirstOrDefault();

    /// <summary>Raporlarda kullanılacak tüm kiralamaları müşteri, araç ve teslim/iade kayıtlarıyla birlikte yükler.</summary>
    private static async Task<List<Rental>> LoadRentalsAsync()
    {
        try
        {
            await using var db = new AppDbContext();
            return await db.Rentals
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.Vehicle)
                .Include(r => r.Handovers)
                .ToListAsync();
        }
        catch (Exception)
        {
            return new List<Rental>();
        }
    }
}
