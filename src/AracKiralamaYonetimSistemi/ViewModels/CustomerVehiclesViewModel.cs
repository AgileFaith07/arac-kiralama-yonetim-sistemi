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
/// Müşteri araç showroom listesindeki yatay bir araç kartını ve detay modalını açma komutunu temsil eder.
/// </summary>
public class VehicleCardItem
{
    private static readonly IBrush AvailableDot = SolidColorBrush.Parse("#16A34A");
    private static readonly IBrush MaintenanceDot = SolidColorBrush.Parse("#D97706");
    private static readonly IBrush InactiveDot = SolidColorBrush.Parse("#64748B");

    private static readonly IBrush AvailableSoftBg = SolidColorBrush.Parse("#1C16A34A");
    private static readonly IBrush MaintenanceSoftBg = SolidColorBrush.Parse("#22D97706");
    private static readonly IBrush InactiveSoftBg = SolidColorBrush.Parse("#2264748B");

    public Vehicle Vehicle { get; }
    public IRelayCommand SelectCommand { get; }
    public bool IsAvailable => Vehicle.Status == VehicleStatus.Available;
    public bool IsUnavailable => !IsAvailable;
    public string ActionButtonText => IsAvailable ? "İncele & Kirala" : "Detayı Gör";

    public string TitleWithYear => $"{Vehicle.Brand} {Vehicle.Model} · {Vehicle.Year}";
    public string DailyRateFormatted => $"{Vehicle.DailyRate:N0} ₺";
    public string MileageFormatted => $"{Vehicle.Mileage:N0} km";

    public string StatusText => Vehicle.Status switch
    {
        VehicleStatus.Available => "Müsait",
        VehicleStatus.Maintenance => "Bakımda",
        VehicleStatus.Inactive => "Pasif",
        _ => Vehicle.Status.ToString()
    };

    public IBrush StatusDotBrush => Vehicle.Status switch
    {
        VehicleStatus.Available => AvailableDot,
        VehicleStatus.Maintenance => MaintenanceDot,
        _ => InactiveDot
    };

    public IBrush StatusSoftBackground => Vehicle.Status switch
    {
        VehicleStatus.Available => AvailableSoftBg,
        VehicleStatus.Maintenance => MaintenanceSoftBg,
        _ => InactiveSoftBg
    };

    public VehicleCardItem(Vehicle vehicle, Action<Vehicle> onSelect)
    {
        Vehicle = vehicle;
        SelectCommand = new RelayCommand(() => onSelect(vehicle));
    }
}

/// <summary>
/// Müşteri araç showroom ekranını, üst kategori çiplerini, sol 6 kriterli filtre panelini ve arkası bulanık detay/kiralama modalını yönetir.
/// </summary>
public partial class CustomerVehiclesViewModel : ViewModelBase
{
    private readonly IVehicleService _vehicleService;
    private readonly IRentalService _rentalService;
    private readonly Action _onRequestCreated;
    private readonly Action<string, bool, bool> _showNotification;
    private List<Vehicle> _allCatalogVehicles = new();
    private bool _isInitializing;

    public ObservableCollection<VehicleCardItem> VehicleCards { get; } = new();
    public ObservableCollection<string> BrandOptions { get; } = new() { "Tümü" };
    public ObservableCollection<string> ModelOptions { get; } = new() { "Tümü" };

    public List<string> CategoryOptions { get; } = new() { "Tümü", "Sedan", "SUV", "Hatchback", "Crossover", "Lüks", "Ticari" };
    public List<string> FuelOptions { get; } = new() { "Tümü", "Benzin", "Dizel", "Hibrit", "Elektrik", "LPG" };
    public List<string> TransmissionOptions { get; } = new() { "Tümü", "Otomatik", "Manuel" };

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedBrand = "Tümü";
    [ObservableProperty] private string _selectedModel = "Tümü";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCatAll))]
    [NotifyPropertyChangedFor(nameof(IsCatSedan))]
    [NotifyPropertyChangedFor(nameof(IsCatSuv))]
    [NotifyPropertyChangedFor(nameof(IsCatHatchback))]
    [NotifyPropertyChangedFor(nameof(IsCatCrossover))]
    [NotifyPropertyChangedFor(nameof(IsCatLuxury))]
    [NotifyPropertyChangedFor(nameof(IsCatCommercial))]
    private string _selectedCategory = "Tümü";

    [ObservableProperty] private string _selectedFuelType = "Tümü";
    [ObservableProperty] private string _selectedTransmission = "Tümü";
    [ObservableProperty] private string _minDailyRateText = string.Empty;
    [ObservableProperty] private string _maxDailyRateText = string.Empty;
    [ObservableProperty] private bool _onlyAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private int _resultCount;

    [ObservableProperty]
    private string _resultCountText = "Araçlar yükleniyor...";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDetailModalOpen))]
    private CustomerVehicleDetailViewModel? _activeDetailModal;

    public bool IsEmpty => ResultCount == 0;
    public bool IsDetailModalOpen => ActiveDetailModal is not null;

    public bool IsCatAll => SelectedCategory == "Tümü";
    public bool IsCatSedan => SelectedCategory == "Sedan";
    public bool IsCatSuv => SelectedCategory == "SUV";
    public bool IsCatHatchback => SelectedCategory == "Hatchback";
    public bool IsCatCrossover => SelectedCategory == "Crossover";
    public bool IsCatLuxury => SelectedCategory == "Lüks";
    public bool IsCatCommercial => SelectedCategory == "Ticari";

    public CustomerVehiclesViewModel() : this(new VehicleService(), new RentalService(), () => { }, (_, _, _) => { })
    {
    }

    public CustomerVehiclesViewModel(
        IVehicleService vehicleService,
        IRentalService rentalService,
        Action onRequestCreated,
        Action<string, bool, bool> showNotification)
    {
        _vehicleService = vehicleService;
        _rentalService = rentalService;
        _onRequestCreated = onRequestCreated;
        _showNotification = showNotification;
        _ = InitializeAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnSelectedModelChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnSelectedCategoryChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnSelectedFuelTypeChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnSelectedTransmissionChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnMinDailyRateTextChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnMaxDailyRateTextChanged(string value) => _ = ApplyFiltersAsync();
    partial void OnOnlyAvailableChanged(bool value) => _ = ApplyFiltersAsync();

    partial void OnSelectedBrandChanged(string value)
    {
        UpdateModelOptionsForBrand(value);
        _ = ApplyFiltersAsync();
    }

    /// <summary>Seçilen aracın detay ve kiralama talebi formunu mevcut vitrinin üzerinde bulanık arka planlı modal olarak açar.</summary>
    private void OpenVehicleDetailModal(Vehicle vehicle)
    {
        ActiveDetailModal = new CustomerVehicleDetailViewModel(
            vehicle,
            _rentalService,
            onGoBack: CloseDetailModal,
            onRequestCreated: () =>
            {
                CloseDetailModal();
                _onRequestCreated();
            },
            showNotification: _showNotification);
    }

    [RelayCommand]
    private void CloseDetailModal()
    {
        ActiveDetailModal = null;
    }

    /// <summary>Üst kategori çipine tıklandığında ilgili kategoriyi seçer.</summary>
    [RelayCommand]
    private void SelectCategory(string category)
    {
        SelectedCategory = category;
    }

    /// <summary>Katalogdaki aktif araçları yükleyip dinamik marka/model filtre seçeneklerini doldurur.</summary>
    public async Task InitializeAsync()
    {
        _isInitializing = true;
        try
        {
            _allCatalogVehicles = await _vehicleService.GetAllAsync(includeInactive: false);

            BrandOptions.Clear();
            BrandOptions.Add("Tümü");
            foreach (var brand in _allCatalogVehicles.Select(v => v.Brand).Distinct().OrderBy(b => b))
                BrandOptions.Add(brand);

            UpdateModelOptionsForBrand("Tümü");
        }
        finally
        {
            _isInitializing = false;
        }

        await ApplyFiltersAsync();
    }

    private void UpdateModelOptionsForBrand(string brand)
    {
        var previousInitializing = _isInitializing;
        _isInitializing = true;

        IEnumerable<Vehicle> source = _allCatalogVehicles;
        if (!string.IsNullOrWhiteSpace(brand) && brand != "Tümü")
            source = source.Where(v => string.Equals(v.Brand, brand, StringComparison.CurrentCultureIgnoreCase));

        ModelOptions.Clear();
        ModelOptions.Add("Tümü");
        foreach (var model in source.Select(v => v.Model).Distinct().OrderBy(m => m))
            ModelOptions.Add(model);

        SelectedModel = "Tümü";
        _isInitializing = previousInitializing;
    }

    /// <summary>Seçilen 6 kriter ve hızlı arama çubuğuna göre araç vitrinini canlı olarak filtreler.</summary>
    [RelayCommand]
    public async Task ApplyFiltersAsync()
    {
        if (_isInitializing)
            return;

        decimal? minRate = TryParseDecimal(MinDailyRateText);
        decimal? maxRate = TryParseDecimal(MaxDailyRateText);

        var results = await _vehicleService.SearchAsync(
            searchText: SearchText,
            brand: SelectedBrand,
            model: SelectedModel,
            category: SelectedCategory,
            fuelType: SelectedFuelType,
            transmission: SelectedTransmission,
            minDailyRate: minRate,
            maxDailyRate: maxRate,
            onlyAvailable: OnlyAvailable);

        VehicleCards.Clear();
        foreach (var vehicle in results)
            VehicleCards.Add(new VehicleCardItem(vehicle, OpenVehicleDetailModal));

        ResultCount = results.Count;
        ResultCountText = results.Count == 0
            ? "Eşleşen araç bulunamadı"
            : $"{results.Count} araç listeleniyor";
    }

    /// <summary>Tüm filtreleri ve hızlı arama çubuğunu tek tıkla sıfırlar (Nielsen: Kullanıcı Kontrolü).</summary>
    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        _isInitializing = true;
        SearchText = string.Empty;
        SelectedBrand = "Tümü";
        UpdateModelOptionsForBrand("Tümü");
        SelectedCategory = "Tümü";
        SelectedFuelType = "Tümü";
        SelectedTransmission = "Tümü";
        MinDailyRateText = string.Empty;
        MaxDailyRateText = string.Empty;
        OnlyAvailable = false;
        _isInitializing = false;

        await ApplyFiltersAsync();
    }

    private static decimal? TryParseDecimal(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var normalized = text.Trim().Replace(".", string.Empty).Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0
            ? value
            : null;
    }
}