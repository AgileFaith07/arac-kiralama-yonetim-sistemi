using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>En çok kiralanan araçlar tablosundaki sıralı satır.</summary>
public record TopVehicleRow(int Rank, string VehicleName, string PlateNumber, int RentalCount, string RevenueText)
{
    public string RankText => $"{Rank}.";
    public string RankedName => $"{Rank}.  {VehicleName}";
}

/// <summary>Kategori dağılımı listesindeki renkli satır.</summary>
public record CategoryRow(string Category, int RentalCount, string RevenueText, string ShareText, string ColorHex)
{
    public Avalonia.Media.IBrush ColorBrush { get; } = Avalonia.Media.SolidColorBrush.Parse(ColorHex);
}

/// <summary>
/// Yönetici rapor ekranının dönem seçimini, 4 KPI kartını, LiveCharts2 grafiklerini (zaman serisi, kategori, durum)
/// ve en çok kiralanan araç / gecikmiş iade tablolarını yönetir.
/// </summary>
public partial class AdminReportsViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");
    private static readonly string[] Palette = { "#F97316", "#3B82F6", "#22C55E", "#A855F7", "#EAB308", "#14B8A6", "#EF4444", "#EC4899" };
    private static readonly SKColor AxisLabelColor = SKColor.Parse("#94A3B8");

    private readonly IReportService _reportService;

    public ObservableCollection<TopVehicleRow> TopVehicles { get; } = new();
    public ObservableCollection<CategoryRow> Categories { get; } = new();
    public ObservableCollection<StaffRentalRow> OverdueRows { get; } = new();

    /// <summary>Grafik açıklama (legend) yazılarının her iki temada okunur gri rengi.</summary>
    public SolidColorPaint LegendTextPaint { get; } = new(AxisLabelColor);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDaily))]
    [NotifyPropertyChangedFor(nameof(IsWeekly))]
    [NotifyPropertyChangedFor(nameof(IsMonthly))]
    [NotifyPropertyChangedFor(nameof(IsAllTime))]
    private ReportPeriod _selectedPeriod = ReportPeriod.Weekly;

    public bool IsDaily => SelectedPeriod == ReportPeriod.Daily;
    public bool IsWeekly => SelectedPeriod == ReportPeriod.Weekly;
    public bool IsMonthly => SelectedPeriod == ReportPeriod.Monthly;
    public bool IsAllTime => SelectedPeriod == ReportPeriod.AllTime;

    [ObservableProperty] private string _periodLabel = string.Empty;
    [ObservableProperty] private string _timelineTitle = string.Empty;

    // KPI kartları
    [ObservableProperty] private int _totalRentals;
    [ObservableProperty] private int _completedRentals;
    [ObservableProperty] private string _activeRentalsText = string.Empty;
    [ObservableProperty] private string _completedRevenueText = "0 ₺";
    [ObservableProperty] private string _lateFeeRevenueText = string.Empty;
    [ObservableProperty] private int _overdueCount;
    [ObservableProperty] private string _overdueFeeText = string.Empty;

    // Grafikler
    [ObservableProperty] private ISeries[] _timelineSeries = Array.Empty<ISeries>();
    [ObservableProperty] private Axis[] _timelineXAxes = Array.Empty<Axis>();
    [ObservableProperty] private Axis[] _timelineYAxes = Array.Empty<Axis>();
    [ObservableProperty] private ISeries[] _categorySeries = Array.Empty<ISeries>();
    [ObservableProperty] private ISeries[] _statusSeries = Array.Empty<ISeries>();

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasNoCategoryData))] private bool _hasCategoryData;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasNoStatusData))] private bool _hasStatusData;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasNoTopVehicles))] private bool _hasTopVehicles;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasNoOverdue))] private bool _hasOverdue;

    public bool HasNoCategoryData => !HasCategoryData;
    public bool HasNoStatusData => !HasStatusData;
    public bool HasNoTopVehicles => !HasTopVehicles;
    public bool HasNoOverdue => !HasOverdue;

    public AdminReportsViewModel() : this(new ReportService())
    {
    }

    public AdminReportsViewModel(IReportService reportService)
    {
        _reportService = reportService;
        _ = LoadAsync();
    }

    /// <summary>Dönem butonundan gelen anahtarla (daily/weekly/monthly/all) raporu yeniden hesaplar.</summary>
    [RelayCommand]
    private async Task SelectPeriodAsync(string key)
    {
        SelectedPeriod = key switch
        {
            "daily" => ReportPeriod.Daily,
            "monthly" => ReportPeriod.Monthly,
            "all" => ReportPeriod.AllTime,
            _ => ReportPeriod.Weekly
        };

        await LoadAsync();
    }

    /// <summary>Seçili dönem için rapor verilerini servisten alır; kartları, grafikleri ve tabloları günceller.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        var report = await _reportService.GetReportAsync(SelectedPeriod);

        PeriodLabel = report.PeriodLabel;
        TimelineTitle = $"Kiralama Talepleri ve Tamamlanan Gelir · {report.TimelineLabel}";

        TotalRentals = report.TotalRentals;
        CompletedRentals = report.CompletedRentals;
        ActiveRentalsText = $"Şu an müşteride: {report.ActiveRentals} araç";
        CompletedRevenueText = $"{report.TotalCompletedRevenue:N0} ₺";
        LateFeeRevenueText = $"+ {report.TotalLateFeeRevenue:N0} ₺ gecikme geliri (ayrı)";
        OverdueCount = report.OverdueCount;
        OverdueFeeText = $"Tahmini gecikme: {report.OverdueRentals.Sum(r => r.EstimatedLateFee):N0} ₺";

        BuildTimelineChart(report.Timeline);
        BuildCategoryChart(report.TopCategories);
        BuildStatusChart(report.StatusBreakdown);

        TopVehicles.Clear();
        var rank = 1;
        foreach (var v in report.TopVehicles)
            TopVehicles.Add(new TopVehicleRow(rank++, v.VehicleName, v.PlateNumber, v.RentalCount, $"{v.TotalRevenue:N0} ₺"));
        HasTopVehicles = TopVehicles.Count > 0;

        OverdueRows.Clear();
        foreach (var rental in report.OverdueRentals)
            OverdueRows.Add(new StaffRentalRow(rental));
        HasOverdue = OverdueRows.Count > 0;
    }

    /// <summary>Talep sayısını sütun (sol eksen), tamamlanan geliri çizgi (sağ eksen) olarak çizer.</summary>
    private void BuildTimelineChart(List<TimelinePointDto> points)
    {
        var orange = SKColor.Parse("#F97316");
        var blue = SKColor.Parse("#3B82F6");

        TimelineSeries = new ISeries[]
        {
            new ColumnSeries<int>
            {
                Name = "Kiralama talebi (adet)",
                Values = points.Select(p => p.RequestCount).ToArray(),
                Fill = new SolidColorPaint(orange),
                Rx = 4,
                Ry = 4,
                MaxBarWidth = 28,
                ScalesYAt = 0
            },
            new LineSeries<double>
            {
                Name = "Tamamlanan gelir (₺)",
                Values = points.Select(p => (double)p.Revenue).ToArray(),
                Stroke = new SolidColorPaint(blue) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 8,
                GeometryFill = new SolidColorPaint(blue),
                GeometryStroke = new SolidColorPaint(blue) { StrokeThickness = 2 },
                LineSmoothness = 0,
                ScalesYAt = 1
            }
        };

        TimelineXAxes = new[]
        {
            new Axis
            {
                Labels = points.Select(p => p.Label).ToArray(),
                LabelsPaint = new SolidColorPaint(AxisLabelColor),
                TextSize = 11,
                LabelsRotation = points.Count > 12 ? 45 : 0,
                SeparatorsPaint = null
            }
        };

        TimelineYAxes = new[]
        {
            new Axis
            {
                Name = "Talep",
                NamePaint = new SolidColorPaint(AxisLabelColor),
                NameTextSize = 11,
                LabelsPaint = new SolidColorPaint(AxisLabelColor),
                TextSize = 11,
                MinLimit = 0,
                MinStep = 1,
                Labeler = value => value.ToString("N0", TrCulture),
                SeparatorsPaint = new SolidColorPaint(AxisLabelColor.WithAlpha(40)) { StrokeThickness = 1 }
            },
            new Axis
            {
                Name = "Gelir (₺)",
                NamePaint = new SolidColorPaint(AxisLabelColor),
                NameTextSize = 11,
                LabelsPaint = new SolidColorPaint(AxisLabelColor),
                TextSize = 11,
                MinLimit = 0,
                Position = AxisPosition.End,
                Labeler = value => value.ToString("N0", TrCulture),
                ShowSeparatorLines = false
            }
        };
    }

    /// <summary>Gerçekleşen kiralamaların kategori dağılımını halka grafik ve renkli liste olarak hazırlar.</summary>
    private void BuildCategoryChart(List<CategoryStatDto> categories)
    {
        var total = categories.Sum(c => c.RentalCount);
        Categories.Clear();

        var series = new List<ISeries>();
        for (var i = 0; i < categories.Count; i++)
        {
            var c = categories[i];
            var color = Palette[i % Palette.Length];
            var share = total == 0 ? 0 : (double)c.RentalCount / total;

            Categories.Add(new CategoryRow(c.Category, c.RentalCount, $"{c.TotalRevenue:N0} ₺", share.ToString("P0", TrCulture), color));
            series.Add(CreatePieSlice(c.Category, c.RentalCount, color, innerRadius: 46));
        }

        CategorySeries = series.ToArray();
        HasCategoryData = series.Count > 0;
    }

    /// <summary>Dönem içinde oluşturulan taleplerin durum dağılımını, durum rozetleriyle aynı renklerde halka grafik yapar.</summary>
    private void BuildStatusChart(List<StatusCountDto> statuses)
    {
        StatusSeries = statuses
            .Select(s => CreatePieSlice(s.StatusText, s.Count, StatusColor(s.Status), innerRadius: 24))
            .ToArray();
        HasStatusData = StatusSeries.Length > 0;
    }

    private static ISeries CreatePieSlice(string name, int value, string colorHex, double innerRadius)
    {
        return new PieSeries<int>
        {
            Name = $"{name} ({value})",
            Values = new[] { value },
            Fill = new SolidColorPaint(SKColor.Parse(colorHex)),
            InnerRadius = innerRadius,
            DataLabelsPaint = new SolidColorPaint(SKColors.White),
            DataLabelsSize = 12,
            DataLabelsPosition = PolarLabelsPosition.Middle,
            DataLabelsFormatter = point => point.Coordinate.PrimaryValue.ToString("N0", TrCulture)
        };
    }

    private static string StatusColor(RentalStatus status) => status switch
    {
        RentalStatus.Pending => "#D97706",
        RentalStatus.Approved => "#2563EB",
        RentalStatus.Rented => "#16A34A",
        RentalStatus.Returned => "#475569",
        RentalStatus.Rejected => "#DC2626",
        RentalStatus.Cancelled => "#64748B",
        _ => "#94A3B8"
    };
}
