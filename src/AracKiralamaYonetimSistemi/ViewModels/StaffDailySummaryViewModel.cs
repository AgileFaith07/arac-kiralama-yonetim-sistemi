using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Günlük operasyon akışındaki tek bir araç hareketini; durum rengi, öncelik bilgisi ve hızlı işlem komutuyla temsil eder.
/// </summary>
public class DailySummaryItem
{
    public StaffRentalRow Row { get; }
    public string CategoryKey { get; }
    public string BadgeText { get; }
    public IBrush AccentBrush { get; }
    public IBrush BadgeSoftBrush { get; }
    public string MetaLine { get; }
    public string Detail { get; }
    public bool IsAlert { get; }
    public bool IsOverdueItem => CategoryKey == "overdue";
    public bool ShowAction { get; }
    public bool IsCompleted => !ShowAction;
    public bool IsDangerAction { get; }
    public bool IsPrimaryAction => ShowAction && !IsDangerAction;
    public string ActionText { get; }
    public IRelayCommand OpenCommand { get; }

    public DailySummaryItem(
        StaffRentalRow row,
        string categoryKey,
        string badgeText,
        IBrush accentBrush,
        IBrush badgeSoftBrush,
        string metaLine,
        string detail,
        bool isAlert,
        string? actionText,
        bool isDangerAction,
        Action<int> onOpen)
    {
        Row = row;
        CategoryKey = categoryKey;
        BadgeText = badgeText;
        AccentBrush = accentBrush;
        BadgeSoftBrush = badgeSoftBrush;
        MetaLine = metaLine;
        Detail = detail;
        IsAlert = isAlert;
        ShowAction = !string.IsNullOrEmpty(actionText);
        IsDangerAction = isDangerAction;
        ActionText = actionText ?? string.Empty;
        OpenCommand = new RelayCommand(() => onOpen(row.Id));
    }
}

/// <summary>
/// Personelin seçilen gün için iadesi geciken, teslimi beklenen, teslim edilen ve iade edilen araçları
/// sol özet paneli ve sağ öncelikli operasyon akışıyla izlediği ekranı yönetir.
/// </summary>
public partial class StaffDailySummaryViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private static readonly IBrush OverdueAccent = SolidColorBrush.Parse("#DC2626");
    private static readonly IBrush OverdueSoft = SolidColorBrush.Parse("#22DC2626");
    private static readonly IBrush PendingAccent = SolidColorBrush.Parse("#2563EB");
    private static readonly IBrush PendingSoft = SolidColorBrush.Parse("#202563EB");
    private static readonly IBrush DeliveredAccent = SolidColorBrush.Parse("#16A34A");
    private static readonly IBrush DeliveredSoft = SolidColorBrush.Parse("#2016A34A");
    private static readonly IBrush ReturnedAccent = SolidColorBrush.Parse("#64748B");
    private static readonly IBrush ReturnedSoft = SolidColorBrush.Parse("#2464748B");

    private readonly IReportService _reportService;
    private readonly Action<int> _openHandover;
    private List<DailySummaryItem> _allItems = new();

    public ObservableCollection<DailySummaryItem> FeedItems { get; } = new();
    public ObservableCollection<DailySummaryItem> DeliveredItems { get; } = new();
    public ObservableCollection<DailySummaryItem> ReturnedItems { get; } = new();
    public ObservableCollection<DailySummaryItem> PendingDeliveryItems { get; } = new();
    public ObservableCollection<DailySummaryItem> OverdueItems { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateTitle))]
    [NotifyPropertyChangedFor(nameof(IsToday))]
    [NotifyPropertyChangedFor(nameof(IsNotToday))]
    private DateTime? _selectedDate = DateTime.Today;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCatAll))]
    [NotifyPropertyChangedFor(nameof(IsCatOverdue))]
    [NotifyPropertyChangedFor(nameof(IsCatPending))]
    [NotifyPropertyChangedFor(nameof(IsCatDelivered))]
    [NotifyPropertyChangedFor(nameof(IsCatReturned))]
    [NotifyPropertyChangedFor(nameof(FeedTitle))]
    private string _selectedCategory = "all";

    [ObservableProperty] private int _totalCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsDeliveredEmpty))] private int _deliveredCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsReturnedEmpty))] private int _returnedCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsPendingEmpty))] private int _pendingDeliveryCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsOverdueEmpty))] private int _overdueCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFeedEmpty))]
    private int _visibleCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoOverdueFee))]
    private bool _hasOverdueFee;

    [ObservableProperty] private string _overdueFeeAmountText = "0 ₺";
    [ObservableProperty] private string _overdueFeeText = "Gecikme yok";
    [ObservableProperty] private string _lastUpdatedText = string.Empty;

    public bool IsFeedEmpty => VisibleCount == 0;
    public bool IsDeliveredEmpty => DeliveredCount == 0;
    public bool IsReturnedEmpty => ReturnedCount == 0;
    public bool IsPendingEmpty => PendingDeliveryCount == 0;
    public bool IsOverdueEmpty => OverdueCount == 0;
    public bool HasNoOverdueFee => !HasOverdueFee;

    public bool IsCatAll => SelectedCategory == "all";
    public bool IsCatOverdue => SelectedCategory == "overdue";
    public bool IsCatPending => SelectedCategory == "pending";
    public bool IsCatDelivered => SelectedCategory == "delivered";
    public bool IsCatReturned => SelectedCategory == "returned";

    public string FeedTitle => SelectedCategory switch
    {
        "overdue" => "İADESİ GECİKEN ARAÇLAR",
        "pending" => "TESLİMİ BEKLENEN ARAÇLAR",
        "delivered" => "BUGÜN TESLİM EDİLEN ARAÇLAR",
        "returned" => "BUGÜN İADE EDİLEN ARAÇLAR",
        _ => "GÜNLÜK OPERASYON AKIŞI (ÖNCELİK SIRASINA GÖRE)"
    };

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
    partial void OnSelectedCategoryChanged(string value) => RebuildFeed();

    /// <summary>Sol özet panelinden bir kategori satırına tıklandığında sağ akışı o gruba göre süzer.</summary>
    [RelayCommand]
    private void SelectCategory(string category)
    {
        SelectedCategory = category;
    }

    /// <summary>Seçilen günün dört hareket listesini rapor servisinden yükler ve öncelikli akışı oluşturur.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        var summary = await _reportService.GetDailySummaryAsync(Day);

        Fill(OverdueItems, summary.OverdueRentals, r => new DailySummaryItem(
            r, "overdue", "GECİKMİŞ", OverdueAccent, OverdueSoft,
            $"{r.CustomerName} · Planlanan iade: {r.Rental.EndDate:dd.MM.yyyy}",
            r.OverdueText, true, "İade Al →", true, _openHandover));

        Fill(PendingDeliveryItems, summary.PendingDelivery, r => new DailySummaryItem(
            r, "pending", "TESLİM BEKLİYOR", PendingAccent, PendingSoft,
            $"{r.CustomerName} · {r.ShortDateRangeText} ({r.RentalDaysText})",
            r.StartInfoText, !r.StartsToday, "Teslim Et →", false, _openHandover));

        Fill(DeliveredItems, summary.DeliveredToday, r => new DailySummaryItem(
            r, "delivered", "TESLİM EDİLDİ", DeliveredAccent, DeliveredSoft,
            $"{r.CustomerName} · Saat {r.PickupTimeText}",
            $"{r.PickupMileage:N0} km ile teslim edildi", false, null, false, _openHandover));

        Fill(ReturnedItems, summary.ReturnedToday, r => new DailySummaryItem(
            r, "returned", "İADE EDİLDİ", ReturnedAccent, ReturnedSoft,
            $"{r.CustomerName} · Saat {r.ReturnTimeText}",
            r.HasLateFee ? $"+{r.Rental.LateFee:N0} ₺ gecikme ücreti ile iade alındı" : "Zamanında iade alındı",
            r.HasLateFee, null, false, _openHandover));

        OverdueCount = OverdueItems.Count;
        PendingDeliveryCount = PendingDeliveryItems.Count;
        DeliveredCount = DeliveredItems.Count;
        ReturnedCount = ReturnedItems.Count;
        TotalCount = OverdueCount + PendingDeliveryCount + DeliveredCount + ReturnedCount;

        _allItems = OverdueItems
            .Concat(PendingDeliveryItems)
            .Concat(DeliveredItems)
            .Concat(ReturnedItems)
            .ToList();

        var estimatedFee = summary.OverdueRentals.Sum(r => r.EstimatedLateFee);
        HasOverdueFee = estimatedFee > 0;
        OverdueFeeAmountText = $"{estimatedFee:N0} ₺";
        OverdueFeeText = HasOverdueFee ? $"Tahmini gecikme: {estimatedFee:N0} ₺" : "Gecikme yok";
        LastUpdatedText = $"Son güncelleme {DateTime.Now:HH:mm}";

        RebuildFeed();
    }

    private void RebuildFeed()
    {
        IEnumerable<DailySummaryItem> filtered = SelectedCategory == "all"
            ? _allItems
            : _allItems.Where(i => i.CategoryKey == SelectedCategory);

        FeedItems.Clear();
        foreach (var item in filtered)
            FeedItems.Add(item);

        VisibleCount = FeedItems.Count;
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