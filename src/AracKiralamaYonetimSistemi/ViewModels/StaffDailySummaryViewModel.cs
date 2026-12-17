using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Günlük özet listelerindeki tek bir satırı; listeye özgü açıklama, uyarı rengi ve isteğe bağlı hızlı işlem butonuyla temsil eder.
/// </summary>
public class DailySummaryItem
{
    public StaffRentalRow Row { get; }
    public string Detail { get; }
    public bool IsAlert { get; }
    public bool ShowAction { get; }
    public string ActionText { get; }
    public IRelayCommand OpenCommand { get; }

    public DailySummaryItem(StaffRentalRow row, string detail, bool isAlert, string? actionText, Action<int> onOpen)
    {
        Row = row;
        Detail = detail;
        IsAlert = isAlert;
        ShowAction = !string.IsNullOrEmpty(actionText);
        ActionText = actionText ?? string.Empty;
        OpenCommand = new RelayCommand(() => onOpen(row.Id));
    }
}

/// <summary>
/// Personelin seçilen gün için teslim edilen, iade edilen, teslimi beklenen ve iadesi geciken araçları
/// dört ayrı listede izlediği günlük işlem özeti ekranını yönetir.
/// </summary>
public partial class StaffDailySummaryViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private readonly IReportService _reportService;
    private readonly Action<int> _openHandover;

    public ObservableCollection<DailySummaryItem> DeliveredItems { get; } = new();
    public ObservableCollection<DailySummaryItem> ReturnedItems { get; } = new();
    public ObservableCollection<DailySummaryItem> PendingDeliveryItems { get; } = new();
    public ObservableCollection<DailySummaryItem> OverdueItems { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateTitle))]
    [NotifyPropertyChangedFor(nameof(IsToday))]
    [NotifyPropertyChangedFor(nameof(IsNotToday))]
    private DateTime? _selectedDate = DateTime.Today;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsDeliveredEmpty))] private int _deliveredCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsReturnedEmpty))] private int _returnedCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsPendingEmpty))] private int _pendingDeliveryCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsOverdueEmpty))] private int _overdueCount;
    [ObservableProperty] private string _overdueFeeText = string.Empty;
    [ObservableProperty] private string _lastUpdatedText = string.Empty;

    public bool IsDeliveredEmpty => DeliveredCount == 0;
    public bool IsReturnedEmpty => ReturnedCount == 0;
    public bool IsPendingEmpty => PendingDeliveryCount == 0;
    public bool IsOverdueEmpty => OverdueCount == 0;

    private DateTime Day => (SelectedDate ?? DateTime.Today).Date;
    public bool IsToday => Day == DateTime.Today;
    public bool IsNotToday => !IsToday;
    public string DateTitle => Day.ToString("dd MMMM yyyy, dddd", TrCulture);

    public StaffDailySummaryViewModel() : this(new ReportService(), _ => { })
    {
    }

    public StaffDailySummaryViewModel(IReportService reportService, Action<int> openHandover)
    {
        _reportService = reportService;
        _openHandover = openHandover;

        _ = LoadAsync();
    }

    partial void OnSelectedDateChanged(DateTime? value) => _ = LoadAsync();

    /// <summary>Seçilen günün dört listesini rapor servisinden yükler.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        var summary = await _reportService.GetDailySummaryAsync(Day);

        Fill(DeliveredItems, summary.DeliveredToday, r =>
            new DailySummaryItem(r, $"Teslim {r.PickupTimeText} · {r.PickupMileage:N0} km", false, null, _openHandover));

        Fill(ReturnedItems, summary.ReturnedToday, r =>
            new DailySummaryItem(r,
                r.HasLateFee ? $"İade {r.ReturnTimeText} · +{r.Rental.LateFee:N0} ₺ gecikme ücreti" : $"İade {r.ReturnTimeText} · zamanında",
                r.HasLateFee, null, _openHandover));

        Fill(PendingDeliveryItems, summary.PendingDelivery, r =>
            new DailySummaryItem(r, $"{r.StartInfoText} · {r.ShortDateRangeText}", !r.StartsToday, "Teslim Et", _openHandover));

        Fill(OverdueItems, summary.OverdueRentals, r =>
            new DailySummaryItem(r, $"Planlanan iade {r.Rental.EndDate:dd.MM} · {r.OverdueText}", true, "İade Al", _openHandover));

        DeliveredCount = DeliveredItems.Count;
        ReturnedCount = ReturnedItems.Count;
        PendingDeliveryCount = PendingDeliveryItems.Count;
        OverdueCount = OverdueItems.Count;

        var estimatedFee = summary.OverdueRentals.Sum(r => r.EstimatedLateFee);
        OverdueFeeText = estimatedFee > 0 ? $"Tahmini gecikme: {estimatedFee:N0} ₺" : "Gecikme yok";
        LastUpdatedText = $"Son güncelleme {DateTime.Now:HH:mm}";
    }

    private static void Fill(ObservableCollection<DailySummaryItem> target, List<Rental> source, Func<StaffRentalRow, DailySummaryItem> map)
    {
        target.Clear();
        foreach (var rental in source)
            target.Add(map(new StaffRentalRow(rental)));
    }

    [RelayCommand]
    private void PreviousDay() => SelectedDate = Day.AddDays(-1);

    [RelayCommand]
    private void NextDay() => SelectedDate = Day.AddDays(1);

    [RelayCommand]
    private void GoToday() => SelectedDate = DateTime.Today;
}
