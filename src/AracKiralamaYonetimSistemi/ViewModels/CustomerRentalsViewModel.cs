using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Müşteri kiralama listesindeki tek bir kaydı, detay modalındaki 4 adımlı süreç çubuğunu ve teslim/iade özetini temsil eder.
/// </summary>
public class CustomerRentalItem
{
    private static readonly IBrush StepDoneBrush = SolidColorBrush.Parse("#16A34A");
    private static readonly IBrush StepCurrentBrush = SolidColorBrush.Parse("#F97316");
    private static readonly IBrush StepOverdueBrush = SolidColorBrush.Parse("#DC2626");
    private static readonly IBrush StepPendingBrush = SolidColorBrush.Parse("#64748B");
    private static readonly IBrush LineDoneBrush = SolidColorBrush.Parse("#22C55E");
    private static readonly IBrush LinePendingBrush = SolidColorBrush.Parse("#4D64748B");
    private static readonly IBrush ActivePriceBrush = SolidColorBrush.Parse("#EA580C");
    private static readonly IBrush MutedPriceBrush = SolidColorBrush.Parse("#94A3B8");

    public Rental Rental { get; }
    public IRelayCommand OpenDetailCommand { get; }
    public IRelayCommand CancelCommand { get; }

    public string VehicleTitle => Rental.Vehicle?.DisplayName ?? $"Araç #{Rental.VehicleId}";
    public string PlateNumber => Rental.Vehicle?.PlateNumber ?? string.Empty;
    public string? ImagePath => Rental.Vehicle?.ImagePath;
    public Bitmap? DetailImage => ImageStorageService.LoadBitmap(ImagePath, decodeWidth: 800);

    public string VehicleSpecsSummary => Rental.Vehicle is null
        ? string.Empty
        : $"{Rental.Vehicle.Category} · {Rental.Vehicle.FuelType} · {Rental.Vehicle.Transmission} · {Rental.Vehicle.Mileage:N0} km";

    public string DateRangeText => $"{Rental.StartDate:dd.MM.yyyy}  →  {Rental.EndDate:dd.MM.yyyy}  ({Rental.RentalDays} gün)";
    public string CreatedAtText => $"Talep Oluşturma: {Rental.CreatedAt:dd.MM.yyyy HH:mm}";
    public string TotalPriceText => $"{Rental.TotalPrice:N0} ₺";
    public string DailyRateText => $"Günlük {Rental.DailyRateSnapshot:N0} ₺";

    public bool CanCancel => Rental.Status == RentalStatus.Pending;
    public bool IsOverdue => Rental.IsOverdue;
    public string OverdueWarningText => $"GECİKMİŞ ({Rental.OverdueDays} gün · Tahmini Gecikme: {Rental.EstimatedLateFee:N0} ₺)";

    public bool HasLateFee => Rental.LateFee > 0;
    public string LateFeeText => $"+ {Rental.LateFee:N0} ₺ gecikme ücreti";

    public bool IsFlowActive => Rental.Status is RentalStatus.Pending or RentalStatus.Approved or RentalStatus.Rented or RentalStatus.Returned;
    public bool IsClosedWithoutRental => !IsFlowActive;

    public string ClosedInfoText => Rental.Status == RentalStatus.Cancelled
        ? "Bu kiralama talebi tarafınızdan iptal edilmiştir."
        : string.IsNullOrWhiteSpace(Rental.RejectionReason)
            ? "Bu kiralama talebi personel tarafından reddedilmiştir."
            : $"Red Nedeni: {Rental.RejectionReason}";

    public IBrush PriceBrush => IsFlowActive ? ActivePriceBrush : MutedPriceBrush;
    public TextDecorationCollection? PriceDecorations => IsFlowActive ? null : TextDecorations.Strikethrough;

    // Teslim ve İade Kayıtları (Modal Detay İçin)
    public bool HasPickupRecord { get; }
    public string PickupSummaryText { get; }
    public bool HasReturnRecord { get; }
    public string ReturnSummaryText { get; }
    public bool HasHandoverRecords => HasPickupRecord || HasReturnRecord;

    // 4 Aşamalı Süreç Çubuğu Renkleri
    private int StepIndex => Rental.Status switch
    {
        RentalStatus.Pending => 1,
        RentalStatus.Approved => 2,
        RentalStatus.Rented => 3,
        RentalStatus.Returned => 4,
        _ => 0
    };

    public IBrush Step1Brush => StepIndex > 1 ? StepDoneBrush : (StepIndex == 1 ? StepCurrentBrush : StepPendingBrush);
    public IBrush Line12Brush => StepIndex >= 2 ? LineDoneBrush : LinePendingBrush;
    public IBrush Step2Brush => StepIndex > 2 ? StepDoneBrush : (StepIndex == 2 ? StepCurrentBrush : StepPendingBrush);
    public IBrush Line23Brush => StepIndex >= 3 ? LineDoneBrush : LinePendingBrush;
    public IBrush Step3Brush => StepIndex > 3 ? StepDoneBrush : (StepIndex == 3 ? (IsOverdue ? StepOverdueBrush : StepCurrentBrush) : StepPendingBrush);
    public IBrush Line34Brush => StepIndex >= 4 ? LineDoneBrush : LinePendingBrush;
    public IBrush Step4Brush => StepIndex == 4 ? StepDoneBrush : StepPendingBrush;

    public string Step1Glyph => StepIndex > 1 ? "✓" : "1";
    public string Step2Glyph => StepIndex > 2 ? "✓" : "2";
    public string Step3Glyph => StepIndex > 3 ? "✓" : (IsOverdue ? "!" : "3");
    public string Step4Glyph => StepIndex == 4 ? "✓" : "4";

    public CustomerRentalItem(Rental rental, Action<CustomerRentalItem> onOpenDetail, Action<Rental> onCancel)
    {
        Rental = rental;
        OpenDetailCommand = new RelayCommand(() => onOpenDetail(this));
        CancelCommand = new RelayCommand(() => onCancel(rental));

        var pickup = rental.Handovers.FirstOrDefault(h => h.HandoverType == HandoverType.Pickup);
        HasPickupRecord = pickup is not null;
        PickupSummaryText = pickup is null
            ? string.Empty
            : $"Teslim: {pickup.HandoverDate:dd.MM.yyyy HH:mm} · {pickup.Mileage:N0} km · Hasar: {(pickup.HasDamage ? "Var" : "Yok")}{(string.IsNullOrWhiteSpace(pickup.DamageNotes) ? "" : $" ({pickup.DamageNotes})")}";

        var ret = rental.Handovers.FirstOrDefault(h => h.HandoverType == HandoverType.Return);
        HasReturnRecord = ret is not null;
        ReturnSummaryText = ret is null
            ? string.Empty
            : $"İade: {ret.HandoverDate:dd.MM.yyyy HH:mm} · {ret.Mileage:N0} km · Hasar: {(ret.HasDamage ? "Var" : "Yok")}{(string.IsNullOrWhiteSpace(ret.DamageNotes) ? "" : $" ({ret.DamageNotes})")}";
    }
}

/// <summary>
/// Müşterinin kiralama geçmişini, bulanık arka planlı detay modalını ve bekleyen talebi iptal etmesini yönetir.
/// </summary>
public partial class CustomerRentalsViewModel : ViewModelBase
{
    private readonly IRentalService _rentalService;
    private readonly Action<string, bool, bool> _showNotification;
    private readonly Action<string, string, Action> _showConfirmation;
    private List<Rental> _allRentals = new();

    public ObservableCollection<CustomerRentalItem> RentalItems { get; } = new();
    public List<string> StatusFilterOptions { get; } = new()
    {
        "Tümü", "Beklemede", "Onaylandı", "Kiralandı", "İade Edildi", "İptal / Red"
    };

    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _pendingCount;
    [ObservableProperty] private int _activeCount;
    [ObservableProperty] private int _completedCount;

    [ObservableProperty] private string _selectedStatusFilter = "Tümü";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private int _visibleCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDetailModalOpen))]
    private CustomerRentalItem? _selectedDetailItem;

    public bool IsEmpty => VisibleCount == 0;
    public bool IsDetailModalOpen => SelectedDetailItem is not null;

    public CustomerRentalsViewModel() : this(new TempCustomerRentalService(), (_, _, _) => { }, (_, _, _) => { })
    {
    }

    public CustomerRentalsViewModel(
        IRentalService rentalService,
        Action<string, bool, bool> showNotification,
        Action<string, string, Action> showConfirmation)
    {
        _rentalService = rentalService;
        _showNotification = showNotification;
        _showConfirmation = showConfirmation;

        _ = LoadRentalsAsync();
    }

    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilter();

    /// <summary>Oturum açmış müşterinin tüm kiralama kayıtlarını veritabanından yükler.</summary>
    [RelayCommand]
    public async Task LoadRentalsAsync()
    {
        var user = SessionService.Instance.CurrentUser;
        if (user is null)
            return;

        _allRentals = await _rentalService.GetByCustomerAsync(user.Id);
        TotalCount = _allRentals.Count;
        PendingCount = _allRentals.Count(r => r.Status == RentalStatus.Pending);
        ActiveCount = _allRentals.Count(r => r.Status == RentalStatus.Approved || r.Status == RentalStatus.Rented);
        CompletedCount = _allRentals.Count(r => r.Status == RentalStatus.Returned);

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<Rental> filtered = SelectedStatusFilter switch
        {
            "Beklemede" => _allRentals.Where(r => r.Status == RentalStatus.Pending),
            "Onaylandı" => _allRentals.Where(r => r.Status == RentalStatus.Approved),
            "Kiralandı" => _allRentals.Where(r => r.Status == RentalStatus.Rented),
            "İade Edildi" => _allRentals.Where(r => r.Status == RentalStatus.Returned),
            "İptal / Red" => _allRentals.Where(r => r.Status == RentalStatus.Cancelled || r.Status == RentalStatus.Rejected),
            _ => _allRentals
        };

        RentalItems.Clear();
        foreach (var rental in filtered)
            RentalItems.Add(new CustomerRentalItem(rental, OpenDetailModal, RequestCancel));

        VisibleCount = RentalItems.Count;
    }

    private void OpenDetailModal(CustomerRentalItem item)
    {
        SelectedDetailItem = item;
    }

    [RelayCommand]
    private void CloseDetailModal()
    {
        SelectedDetailItem = null;
    }

    /// <summary>Beklemedeki kiralama talebini iptal etmeden önce kullanıcıdan onay alır (Nielsen: Hataları Önleme).</summary>
    private void RequestCancel(Rental rental)
    {
        var user = SessionService.Instance.CurrentUser;
        if (user is null) return;

        var vehicleName = rental.Vehicle?.DisplayName ?? $"Araç #{rental.VehicleId}";
        _showConfirmation(
            "Kiralama Talebini İptal Et",
            $"{vehicleName} ({rental.StartDate:dd.MM.yyyy} - {rental.EndDate:dd.MM.yyyy}) için oluşturduğunuz talebi iptal etmek istediğinize emin misiniz?",
            async () =>
            {
                var result = await _rentalService.CancelByCustomerAsync(rental.Id, user.Id);
                if (!result.IsSuccess)
                {
                    _showNotification(result.Message, true, false);
                    return;
                }

                SelectedDetailItem = null;
                await LoadRentalsAsync();
                _showNotification(result.Message, false, true);
            });
    }
}