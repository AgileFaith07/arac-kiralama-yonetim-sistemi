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
/// Müşteri araç galerisindeki tek bir araç kartını ve detay açma komutunu temsil eder.
/// </summary>
public class VehicleCardItem
{
    public Vehicle Vehicle { get; }
    public IRelayCommand SelectCommand { get; }
    public bool IsAvailable => Vehicle.Status == VehicleStatus.Available;
    public bool IsUnavailable => !IsAvailable;
    public string ActionButtonText => IsAvailable ? "İncele & Kirala" : "Detayı Gör";

    public VehicleCardItem(Vehicle vehicle, Action<Vehicle> onSelect)
    {
        Vehicle = vehicle;
        SelectCommand = new RelayCommand(() => onSelect(vehicle));
    }
}

/// <summary>
/// Müşteri araç listeleme, 6 kriterli filtreleme (marka, model, kategori, yakıt, vites, ücret) ve hızlı arama ekranını yönetir.
/// </summary>
public partial class CustomerVehiclesViewModel : ViewModelBase
{
    private readonly IVehicleService _vehicleService;
    private readonly Action<Vehicle> _onOpenDetail;
    private List<Vehicle> _allCatalogVehicles = new();
    private bool _isInitializing;

    public ObservableCollection<VehicleCardItem> VehicleCards { get; } = new();
    public ObservableCollection<string> BrandOptions { get; } = new() { "Tümü" };
    public ObservableCollection<string> ModelOptions { get; } = new() { "Tümü" };

    public List<string> CategoryOptions { get; } = new() { "Tümü", "Sedan", "SUV", "Hatchback", "Crossover", "Ticari", "Lüks" };
    public List<string> FuelOptions { get; } = new() { "Tümü", "Benzin", "Dizel", "Hibrit", "Elektrik", "LPG" };
    public List<string> TransmissionOptions { get; } = new() { "Tümü", "Otomatik", "Manuel" };

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedBrand = "Tümü";
    [ObservableProperty] private string _selectedModel = "Tümü";
    [ObservableProperty] private string _selectedCategory = "Tümü";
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

    public bool IsEmpty => ResultCount == 0;

    public CustomerVehiclesViewModel() : this(new VehicleService(), _ => { })
    {
    }

    public CustomerVehiclesViewModel(IVehicleService vehicleService, Action<Vehicle> onOpenDetail)
    {
        _vehicleService = vehicleService;
        _onOpenDetail = onOpenDetail;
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
            VehicleCards.Add(new VehicleCardItem(vehicle, _onOpenDetail));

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

        var normalized = text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0
            ? value
            : null;
    }
}