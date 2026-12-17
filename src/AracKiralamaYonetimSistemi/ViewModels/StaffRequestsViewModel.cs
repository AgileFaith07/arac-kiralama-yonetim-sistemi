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
/// Personelin kiralama taleplerini müşteri bilgileriyle listelediği, durum/arama filtresi uyguladığı
/// ve Beklemede talepleri onayladığı ya da reddettiği ekranı yönetir.
/// </summary>
public partial class StaffRequestsViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private readonly IRentalService _rentalService;
    private readonly Action<string, bool, bool> _showNotification;
    private readonly Action<string, string, Action> _showConfirmation;
    private readonly Action<int> _openHandover;
    private List<Rental> _allRentals = new();

    public ObservableCollection<StaffRentalRow> Rows { get; } = new();

    public List<string> StatusFilterOptions { get; } = new()
    {
        "Tümü", "Beklemede", "Onaylandı", "Kiralandı", "Gecikmiş", "İade Edildi", "Reddedildi", "İptal Edildi"
    };

    [ObservableProperty] private int _pendingCount;
    [ObservableProperty] private int _approvedCount;
    [ObservableProperty] private int _rentedCount;
    [ObservableProperty] private int _overdueCount;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedStatusFilter = "Tümü";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private int _visibleCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(HasNoSelection))]
    [NotifyPropertyChangedFor(nameof(CanDecide))]
    [NotifyPropertyChangedFor(nameof(CanOpenHandover))]
    private StaffRentalRow? _selectedRow;

    [ObservableProperty] private string _rejectReason = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetailError))]
    private string _detailErrorMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDecide))]
    private bool _isBusy;

    public bool IsEmpty => VisibleCount == 0;
    public bool HasSelection => SelectedRow is not null;
    public bool HasNoSelection => SelectedRow is null;
    public bool HasDetailError => !string.IsNullOrWhiteSpace(DetailErrorMessage);
    public bool CanDecide => SelectedRow?.Status == RentalStatus.Pending && !IsBusy;
    public bool CanOpenHandover => SelectedRow?.Status is RentalStatus.Approved or RentalStatus.Rented;

    public StaffRequestsViewModel() : this(new RentalService(), (_, _, _) => { }, (_, _, _) => { }, _ => { })
    {
    }

    public StaffRequestsViewModel(
        IRentalService rentalService,
        Action<string, bool, bool> showNotification,
        Action<string, string, Action> showConfirmation,
        Action<int> openHandover)
    {
        _rentalService = rentalService;
        _showNotification = showNotification;
        _showConfirmation = showConfirmation;
        _openHandover = openHandover;

        _ = LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();

    partial void OnSelectedRowChanged(StaffRentalRow? value)
    {
        RejectReason = string.Empty;
        DetailErrorMessage = string.Empty;
    }

    /// <summary>Tüm kiralama taleplerini veritabanından yükler, özet sayaçlarını ve listeyi yeniler.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        var selectedId = SelectedRow?.Id;
        _allRentals = await _rentalService.GetAllAsync();

        PendingCount = _allRentals.Count(r => r.Status == RentalStatus.Pending);
        ApprovedCount = _allRentals.Count(r => r.Status == RentalStatus.Approved);
        RentedCount = _allRentals.Count(r => r.Status == RentalStatus.Rented);
        OverdueCount = _allRentals.Count(r => r.IsOverdue);

        ApplyFilters(selectedId);
    }

    private void ApplyFilters() => ApplyFilters(SelectedRow?.Id);

    private void ApplyFilters(int? keepSelectedId)
    {
        IEnumerable<Rental> query = _allRentals;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim().TrimStart('#');
            query = query.Where(r =>
                r.Id.ToString() == term ||
                ContainsTr(r.Customer?.FullName, term) ||
                ContainsTr(r.Customer?.Email, term) ||
                ContainsTr(r.Customer?.Phone, term) ||
                ContainsTr(r.Vehicle?.PlateNumber, term) ||
                ContainsTr(r.Vehicle?.Brand, term) ||
                ContainsTr(r.Vehicle?.Model, term));
        }

        query = SelectedStatusFilter switch
        {
            "Beklemede" => query.Where(r => r.Status == RentalStatus.Pending),
            "Onaylandı" => query.Where(r => r.Status == RentalStatus.Approved),
            "Kiralandı" => query.Where(r => r.Status == RentalStatus.Rented),
            "Gecikmiş" => query.Where(r => r.IsOverdue),
            "İade Edildi" => query.Where(r => r.Status == RentalStatus.Returned),
            "Reddedildi" => query.Where(r => r.Status == RentalStatus.Rejected),
            "İptal Edildi" => query.Where(r => r.Status == RentalStatus.Cancelled),
            _ => query
        };

        // Bekleyen talepler en üstte, ardından en yeni talepler
        var ordered = query
            .OrderBy(r => r.Status == RentalStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => new StaffRentalRow(r))
            .ToList();

        Rows.Clear();
        foreach (var row in ordered)
            Rows.Add(row);

        VisibleCount = Rows.Count;
        SelectedRow = keepSelectedId.HasValue ? Rows.FirstOrDefault(r => r.Id == keepSelectedId.Value) : null;
    }

    /// <summary>Arama metnini ve durum filtresini varsayılana döndürür.</summary>
    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedStatusFilter = "Tümü";
    }

    /// <summary>Özet kartına tıklandığında listeyi ilgili duruma göre filtreler.</summary>
    [RelayCommand]
    private void FilterBy(string status)
    {
        SelectedStatusFilter = status;
    }

    /// <summary>Seçili Beklemede talebi onay penceresinden sonra müsaitliği yeniden kontrol ederek onaylar.</summary>
    [RelayCommand]
    private void RequestApprove()
    {
        if (SelectedRow is not { Status: RentalStatus.Pending } row)
            return;

        _showConfirmation(
            "Talebi Onayla",
            $"{row.CustomerName} adlı müşterinin {row.VehicleTitle} ({row.DateRangeText}) talebini onaylamak istiyor musunuz?\n\nOnay sırasında aracın müsaitliği yeniden kontrol edilecektir.",
            async () =>
            {
                var staff = SessionService.Instance.CurrentUser;
                if (staff is null) return;

                IsBusy = true;
                try
                {
                    var result = await _rentalService.ApproveAsync(row.Id, staff.Id);
                    if (!result.IsSuccess)
                    {
                        DetailErrorMessage = result.Message;
                        _showNotification(result.Message, true, false);
                        return;
                    }

                    await LoadAsync();
                    _showNotification(result.Message, false, true);
                }
                finally
                {
                    IsBusy = false;
                }
            });
    }

    /// <summary>Seçili Beklemede talebi isteğe bağlı red nedeniyle, onay penceresinden sonra reddeder.</summary>
    [RelayCommand]
    private void RequestReject()
    {
        if (SelectedRow is not { Status: RentalStatus.Pending } row)
            return;

        var reason = RejectReason;
        _showConfirmation(
            "Talebi Reddet",
            $"{row.CustomerName} adlı müşterinin {row.VehicleTitle} talebini reddetmek istediğinize emin misiniz?" +
            (string.IsNullOrWhiteSpace(reason) ? string.Empty : $"\n\nRed nedeni: {reason.Trim()}"),
            async () =>
            {
                var staff = SessionService.Instance.CurrentUser;
                if (staff is null) return;

                IsBusy = true;
                try
                {
                    var result = await _rentalService.RejectAsync(row.Id, staff.Id, reason);
                    if (!result.IsSuccess)
                    {
                        DetailErrorMessage = result.Message;
                        _showNotification(result.Message, true, false);
                        return;
                    }

                    await LoadAsync();
                    _showNotification(result.Message, false, true);
                }
                finally
                {
                    IsBusy = false;
                }
            });
    }

    /// <summary>Onaylı veya aktif kiralamayı Teslim ve İade ekranında seçili olarak açar.</summary>
    [RelayCommand]
    private void OpenHandover()
    {
        if (SelectedRow is not null && CanOpenHandover)
            _openHandover(SelectedRow.Id);
    }

    private static bool ContainsTr(string? source, string term)
    {
        return !string.IsNullOrEmpty(source) &&
               TrCulture.CompareInfo.IndexOf(source, term, CompareOptions.IgnoreCase) >= 0;
    }
}
