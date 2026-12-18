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
/// Personelin onaylı kiralamalarda aracı teslim ettiği ve aktif kiralamalarda iade aldığı ekranı yönetir;
/// kilometre/hasar kaydını, canlı kilometre kontrolünü ve gecikme ücreti uyarısını sağlar.
/// </summary>
public partial class StaffHandoverViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private readonly IRentalService _rentalService;
    private readonly Action<string, bool, bool> _showNotification;
    private readonly Action<string, string, Action> _showConfirmation;
    private List<Rental> _activeRentals = new();
    private int? _pendingPreselectId;

    public ObservableCollection<StaffRentalRow> Rows { get; } = new();

    public List<string> FilterOptions { get; } = new()
    {
        "Tümü", "Teslim Bekleyen", "Bugün Teslim", "Aktif Kiralama", "Gecikmiş"
    };

    [ObservableProperty] private int _awaitingPickupCount;
    [ObservableProperty] private int _todayPickupCount;
    [ObservableProperty] private int _activeCount;
    [ObservableProperty] private int _overdueCount;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedFilter = "Tümü";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private int _visibleCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(HasNoSelection))]
    [NotifyPropertyChangedFor(nameof(IsPickupMode))]
    [NotifyPropertyChangedFor(nameof(IsReturnMode))]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    [NotifyPropertyChangedFor(nameof(SubmitButtonText))]
    [NotifyPropertyChangedFor(nameof(ReferenceMileageLabel))]
    [NotifyPropertyChangedFor(nameof(ReferenceMileageText))]
    [NotifyPropertyChangedFor(nameof(MileageFieldLabel))]
    [NotifyPropertyChangedFor(nameof(CanSubmit))]
    private StaffRentalRow? _selectedRow;

    [ObservableProperty] private string _mileageText = string.Empty;
    [ObservableProperty] private bool _hasDamage;
    [ObservableProperty] private string _damageNotes = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMileageWarning))]
    [NotifyPropertyChangedFor(nameof(CanSubmit))]
    private string _mileageWarning = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDrivenKm))]
    private string _drivenKmText = string.Empty;

    public bool HasDrivenKm => !string.IsNullOrEmpty(DrivenKmText);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBlockingWarning))]
    [NotifyPropertyChangedFor(nameof(CanSubmit))]
    private string _blockingWarning = string.Empty;

    [ObservableProperty] private bool _hasLateFeeWarning;
    [ObservableProperty] private string _lateFeeWarningText = string.Empty;
    [ObservableProperty] private string _lateFeeDetailText = string.Empty;
    [ObservableProperty] private string _grandTotalText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFormError))]
    private string _formErrorMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSubmit))]
    private bool _isBusy;

    public bool IsEmpty => VisibleCount == 0;
    public bool HasSelection => SelectedRow is not null;
    public bool HasNoSelection => SelectedRow is null;
    public bool IsPickupMode => SelectedRow?.Status == RentalStatus.Approved;
    public bool IsReturnMode => SelectedRow?.Status == RentalStatus.Rented;
    public bool HasMileageWarning => !string.IsNullOrWhiteSpace(MileageWarning);
    public bool HasBlockingWarning => !string.IsNullOrWhiteSpace(BlockingWarning);
    public bool HasFormError => !string.IsNullOrWhiteSpace(FormErrorMessage);
    public bool CanSubmit => HasSelection && !HasBlockingWarning && !HasMileageWarning && !IsBusy;

    public string FormTitle => IsPickupMode ? "Araç Teslim Formu" : "Araç İade Formu";
    public string SubmitButtonText => IsPickupMode ? "Aracı Teslim Et" : "İadeyi Tamamla";
    public string MileageFieldLabel => IsPickupMode ? "Teslim Kilometresi *" : "İade Kilometresi *";
    public string ReferenceMileageLabel => IsPickupMode ? "Aracın kayıtlı kilometresi" : "Teslim anındaki kilometre";
    public string ReferenceMileageText => SelectedRow is null
        ? string.Empty
        : $"{(IsPickupMode ? SelectedRow.VehicleMileage : SelectedRow.PickupMileage):N0} km";

    public StaffHandoverViewModel() : this(new RentalService(), (_, _, _) => { }, (_, _, _) => { }, null)
    {
    }

    public StaffHandoverViewModel(
        IRentalService rentalService,
        Action<string, bool, bool> showNotification,
        Action<string, string, Action> showConfirmation,
        int? preselectRentalId)
    {
        _rentalService = rentalService;
        _showNotification = showNotification;
        _showConfirmation = showConfirmation;
        _pendingPreselectId = preselectRentalId;

        _ = LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters(SelectedRow?.Id);
    partial void OnSelectedFilterChanged(string value) => ApplyFilters(SelectedRow?.Id);
    partial void OnMileageTextChanged(string value) => RecalculateForm();
    partial void OnSelectedRowChanged(StaffRentalRow? value) => ResetForm();

    /// <summary>Onaylı (teslim bekleyen) ve kiralandı (aktif) durumundaki kiralamaları yükler.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        var keepId = _pendingPreselectId ?? SelectedRow?.Id;
        _pendingPreselectId = null;

        var all = await _rentalService.GetAllAsync();
        _activeRentals = all
            .Where(r => r.Status is RentalStatus.Approved or RentalStatus.Rented)
            .ToList();

        AwaitingPickupCount = _activeRentals.Count(r => r.Status == RentalStatus.Approved);
        TodayPickupCount = _activeRentals.Count(r => r.Status == RentalStatus.Approved && r.StartDate.Date == DateTime.Today);
        ActiveCount = _activeRentals.Count(r => r.Status == RentalStatus.Rented);
        OverdueCount = _activeRentals.Count(r => r.IsOverdue);

        ApplyFilters(keepId);
    }

    private void ApplyFilters(int? keepSelectedId)
    {
        IEnumerable<Rental> query = _activeRentals;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim().TrimStart('#');
            query = query.Where(r =>
                r.Id.ToString() == term ||
                ContainsTr(r.Customer?.FullName, term) ||
                ContainsTr(r.Customer?.Phone, term) ||
                ContainsTr(r.Vehicle?.PlateNumber, term) ||
                ContainsTr(r.Vehicle?.Brand, term) ||
                ContainsTr(r.Vehicle?.Model, term));
        }

        query = SelectedFilter switch
        {
            "Teslim Bekleyen" => query.Where(r => r.Status == RentalStatus.Approved),
            "Bugün Teslim" => query.Where(r => r.Status == RentalStatus.Approved && r.StartDate.Date == DateTime.Today),
            "Aktif Kiralama" => query.Where(r => r.Status == RentalStatus.Rented),
            "Gecikmiş" => query.Where(r => r.IsOverdue),
            _ => query
        };

        // Gecikmiş iadeler en üstte, ardından teslim bekleyenler başlangıç tarihine göre
        var ordered = query
            .OrderByDescending(r => r.IsOverdue)
            .ThenBy(r => r.Status == RentalStatus.Approved ? r.StartDate : r.EndDate)
            .Select(r => new StaffRentalRow(r))
            .ToList();

        Rows.Clear();
        foreach (var row in ordered)
            Rows.Add(row);

        VisibleCount = Rows.Count;
        SelectedRow = keepSelectedId.HasValue ? Rows.FirstOrDefault(r => r.Id == keepSelectedId.Value) : null;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedFilter = "Tümü";
    }

    [RelayCommand]
    private void FilterBy(string filter)
    {
        SelectedFilter = filter;
    }

    /// <summary>Seçim değiştiğinde formu, varsayılan kilometreyi ve teslim engeli uyarılarını hazırlar.</summary>
    private void ResetForm()
    {
        FormErrorMessage = string.Empty;
        HasDamage = false;
        DamageNotes = string.Empty;
        BlockingWarning = SelectedRow is null ? string.Empty : FindBlockingWarning(SelectedRow.Rental);

        if (SelectedRow is null)
        {
            MileageText = string.Empty;
            return;
        }

        var reference = IsPickupMode ? SelectedRow.VehicleMileage : SelectedRow.PickupMileage;
        MileageText = reference.ToString(CultureInfo.InvariantCulture);
        RecalculateForm();
    }

    /// <summary>Girilen kilometreyi canlı doğrular, kullanılan km'yi ve iade modunda gecikme ücretini hesaplar.</summary>
    private void RecalculateForm()
    {
        MileageWarning = string.Empty;
        DrivenKmText = string.Empty;
        HasLateFeeWarning = false;
        LateFeeWarningText = string.Empty;
        LateFeeDetailText = string.Empty;
        GrandTotalText = string.Empty;

        if (SelectedRow is null)
            return;

        var rental = SelectedRow.Rental;
        var reference = IsPickupMode ? SelectedRow.VehicleMileage : SelectedRow.PickupMileage;

        if (!TryParseMileage(MileageText, out var mileage))
        {
            MileageWarning = "Kilometre geçerli bir tam sayı olmalıdır.";
        }
        else if (mileage < reference)
        {
            MileageWarning = IsPickupMode
                ? $"Teslim kilometresi aracın kayıtlı kilometresinden ({reference:N0} km) düşük olamaz."
                : $"İade kilometresi teslim kilometresinden ({reference:N0} km) düşük olamaz.";
        }
        else if (IsReturnMode)
        {
            DrivenKmText = $"Kiralama süresince kullanılan: {mileage - reference:N0} km";
        }

        if (!IsReturnMode)
            return;

        var overdueDays = RentalPricing.CalculateOverdueDays(rental.EndDate, DateTime.Now);
        var lateFee = RentalPricing.CalculateLateFee(rental.EndDate, DateTime.Now, rental.DailyRateSnapshot);
        HasLateFeeWarning = overdueDays > 0;
        if (HasLateFeeWarning)
        {
            LateFeeWarningText = $"GECİKMİŞ İADE · {lateFee:N0} ₺ gecikme ücreti uygulanacak";
            LateFeeDetailText = $"Planlanan iade {rental.EndDate:dd.MM.yyyy} · {overdueDays} gün × {rental.DailyRateSnapshot:N0} ₺ (rezervasyon günlük ücreti)";
        }

        GrandTotalText = $"{rental.TotalPrice + lateFee:N0} ₺";
    }

    /// <summary>Teslim modunda aracın neden teslim edilemeyeceğini önceden tespit eder (Nielsen: Hataları Önleme).</summary>
    private string FindBlockingWarning(Rental rental)
    {
        if (rental.Status != RentalStatus.Approved)
            return string.Empty;

        if (rental.Vehicle is not null && rental.Vehicle.Status != VehicleStatus.Available)
            return "Araç bakımda veya pasif durumda olduğu için teslim edilemez.";

        var otherActive = _activeRentals.FirstOrDefault(r =>
            r.VehicleId == rental.VehicleId && r.Status == RentalStatus.Rented && r.Id != rental.Id);
        if (otherActive is not null)
        {
            return otherActive.IsOverdue
                ? $"Bu araç önceki kiralamada {otherActive.OverdueDays} gündür gecikmiş durumda ({otherActive.Customer?.FullName}). İade alınmadan yeniden teslim edilemez."
                : $"Bu araç şu anda {otherActive.Customer?.FullName} adlı müşteride kiralık. İade alınmadan teslim edilemez.";
        }

        if (rental.StartDate.Date > DateTime.Today)
            return $"Teslim, kiralama başlangıç tarihi olan {rental.StartDate:dd.MM.yyyy} gününden itibaren yapılabilir.";

        if (rental.EndDate.Date <= DateTime.Today)
            return "Kiralama süresi dolmuş onaylı talep için araç teslimi yapılamaz.";

        return string.Empty;
    }

    /// <summary>Formu onay penceresinden sonra teslim veya iade işlemi olarak servise gönderir.</summary>
    [RelayCommand]
    private void RequestSubmit()
    {
        if (SelectedRow is null || !CanSubmit)
            return;

        if (!TryParseMileage(MileageText, out var mileage))
        {
            FormErrorMessage = "Kilometre geçerli bir tam sayı olmalıdır.";
            return;
        }

        if (HasDamage && string.IsNullOrWhiteSpace(DamageNotes))
        {
            FormErrorMessage = "Hasar işaretlendiğinde hasar açıklaması boş bırakılamaz.";
            return;
        }

        FormErrorMessage = string.Empty;
        var row = SelectedRow;
        var isPickup = IsPickupMode;
        var hasDamage = HasDamage;
        var notes = DamageNotes;

        var message = isPickup
            ? $"{row.PlateNumber} plakalı {row.VehicleTitle} aracı {row.CustomerName} adlı müşteriye {mileage:N0} km ile teslim edilecek. Onaylıyor musunuz?"
            : $"{row.PlateNumber} plakalı araç {mileage:N0} km ile iade alınacak.{(HasLateFeeWarning ? $"\n\n{LateFeeWarningText}" : string.Empty)}\n\nOnaylıyor musunuz?";

        _showConfirmation(isPickup ? "Araç Teslimi" : "Araç İadesi", message, async () =>
        {
            var staff = SessionService.Instance.CurrentUser;
            if (staff is null) return;

            IsBusy = true;
            try
            {
                var result = isPickup
                    ? await _rentalService.DeliverVehicleAsync(row.Id, staff.Id, mileage, hasDamage, notes)
                    : await _rentalService.ReturnVehicleAsync(row.Id, staff.Id, mileage, hasDamage, notes);

                if (!result.IsSuccess)
                {
                    FormErrorMessage = result.Message;
                    _showNotification(result.Message, true, false);
                    return;
                }

                SelectedRow = null;
                await LoadAsync();
                _showNotification(result.Message, false, true);
            }
            finally
            {
                IsBusy = false;
            }
        });
    }

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedRow = null;
    }

    private static bool TryParseMileage(string? text, out int mileage)
    {
        var cleaned = (text ?? string.Empty).Replace(".", string.Empty).Replace(" ", string.Empty).Trim();
        return int.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out mileage) && mileage >= 0;
    }

    private static bool ContainsTr(string? source, string term)
    {
        return !string.IsNullOrEmpty(source) &&
               TrCulture.CompareInfo.IndexOf(source, term, CompareOptions.IgnoreCase) >= 0;
    }
}
