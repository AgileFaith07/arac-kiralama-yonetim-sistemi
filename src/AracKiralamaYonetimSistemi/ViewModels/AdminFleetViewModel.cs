using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Yönetici araç filosu ekranının listeleme, filtreleme, 10 alanlı ekleme/düzenleme, bakım ve silme/pasifleştirme akışını yönetir.
/// </summary>
public partial class AdminFleetViewModel : ViewModelBase
{
    private readonly IVehicleService _vehicleService;
    private readonly Action<string, bool, bool> _showNotification;
    private readonly Action<string, string, Action> _showConfirmation;
    private List<Vehicle> _allVehicles = new();
    private int _editingVehicleId;

    public ObservableCollection<Vehicle> Vehicles { get; } = new();

    public List<string> StatusFilterOptions { get; } = new() { "Tümü", "Müsait", "Bakımda", "Pasif" };
    public List<string> CategoryOptions { get; } = new() { "Sedan", "SUV", "Hatchback", "Crossover", "Ticari", "Lüks" };
    public List<string> FuelOptions { get; } = new() { "Benzin", "Dizel", "Hibrit", "Elektrik", "LPG" };
    public List<string> TransmissionOptions { get; } = new() { "Otomatik", "Manuel" };
    public List<string> VehicleStatusOptions { get; } = new() { "Müsait", "Bakımda", "Pasif" };

    // KPI Sayaçları
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _availableCount;
    [ObservableProperty] private int _maintenanceCount;
    [ObservableProperty] private int _inactiveCount;

    // Liste Filtreleri
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedStatusFilter = "Tümü";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedVehicle))]
    private Vehicle? _selectedVehicle;

    // 10 Alanlı Form Özellikleri
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormHeaderTitle))]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    private bool _isEditMode;

    [ObservableProperty] private string _plateNumber = string.Empty;
    [ObservableProperty] private string _brand = string.Empty;
    [ObservableProperty] private string _model = string.Empty;
    [ObservableProperty] private string _yearText = DateTime.Now.Year.ToString();
    [ObservableProperty] private string _category = "Sedan";
    [ObservableProperty] private string _fuelType = "Benzin";
    [ObservableProperty] private string _transmission = "Otomatik";
    [ObservableProperty] private string _mileageText = "0";
    [ObservableProperty] private string _dailyRateText = string.Empty;
    [ObservableProperty] private int _selectedStatusIndex;
    [ObservableProperty] private string? _imagePath;
    [ObservableProperty] private Bitmap? _previewBitmap;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFormError))]
    private string _formErrorMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool HasSelectedVehicle => SelectedVehicle is not null;
    public bool HasFormError => !string.IsNullOrWhiteSpace(FormErrorMessage);
    public bool IsNotBusy => !IsBusy;
    public string FormHeaderTitle => IsEditMode ? "Araç Bilgilerini Düzenle" : "Yeni Araç Ekle";
    public string SaveButtonText => IsEditMode ? "Değişiklikleri Kaydet" : "Filoya Ekle";

    public AdminFleetViewModel() : this(new VehicleService(), (_, _, _) => { }, (_, _, _) => { })
    {
    }

    public AdminFleetViewModel(
        IVehicleService vehicleService,
        Action<string, bool, bool> showNotification,
        Action<string, string, Action> showConfirmation)
    {
        _vehicleService = vehicleService;
        _showNotification = showNotification;
        _showConfirmation = showConfirmation;

        _ = LoadVehiclesAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();

    partial void OnSelectedVehicleChanged(Vehicle? value)
    {
        if (value is null)
            return;

        LoadVehicleIntoForm(value);
    }

    /// <summary>Tüm filoyu (pasif araçlar dahil) veritabanından çeker ve özet kartlarını günceller.</summary>
    [RelayCommand]
    public async Task LoadVehiclesAsync()
    {
        _allVehicles = await _vehicleService.GetAllAsync(includeInactive: true);
        TotalCount = _allVehicles.Count;
        AvailableCount = _allVehicles.Count(v => v.Status == VehicleStatus.Available);
        MaintenanceCount = _allVehicles.Count(v => v.Status == VehicleStatus.Maintenance);
        InactiveCount = _allVehicles.Count(v => v.Status == VehicleStatus.Inactive);
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<Vehicle> query = _allVehicles;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim();
            query = query.Where(v =>
                v.PlateNumber.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                v.Brand.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                v.Model.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                v.Category.Contains(term, StringComparison.CurrentCultureIgnoreCase));
        }

        query = SelectedStatusFilter switch
        {
            "Müsait" => query.Where(v => v.Status == VehicleStatus.Available),
            "Bakımda" => query.Where(v => v.Status == VehicleStatus.Maintenance),
            "Pasif" => query.Where(v => v.Status == VehicleStatus.Inactive),
            _ => query
        };

        Vehicles.Clear();
        foreach (var vehicle in query)
            Vehicles.Add(vehicle);
    }

    private void LoadVehicleIntoForm(Vehicle vehicle)
    {
        _editingVehicleId = vehicle.Id;
        IsEditMode = true;
        FormErrorMessage = string.Empty;

        PlateNumber = vehicle.PlateNumber;
        Brand = vehicle.Brand;
        Model = vehicle.Model;
        YearText = vehicle.Year.ToString();
        Category = CategoryOptions.Contains(vehicle.Category) ? vehicle.Category : CategoryOptions[0];
        FuelType = FuelOptions.Contains(vehicle.FuelType) ? vehicle.FuelType : FuelOptions[0];
        Transmission = TransmissionOptions.Contains(vehicle.Transmission) ? vehicle.Transmission : TransmissionOptions[0];
        MileageText = vehicle.Mileage.ToString();
        DailyRateText = vehicle.DailyRate.ToString("0.##", CultureInfo.InvariantCulture);
        SelectedStatusIndex = vehicle.Status switch
        {
            VehicleStatus.Available => 0,
            VehicleStatus.Maintenance => 1,
            VehicleStatus.Inactive => 2,
            _ => 0
        };
        ImagePath = vehicle.ImagePath;
        PreviewBitmap = ImageStorageService.LoadBitmap(vehicle.ImagePath);
    }

    /// <summary>Formu temizleyerek yeni araç ekleme moduna geçirir.</summary>
    [RelayCommand]
    private void StartNewVehicle()
    {
        SelectedVehicle = null;
        _editingVehicleId = 0;
        IsEditMode = false;
        FormErrorMessage = string.Empty;

        PlateNumber = string.Empty;
        Brand = string.Empty;
        Model = string.Empty;
        YearText = DateTime.Now.Year.ToString();
        Category = "Sedan";
        FuelType = "Benzin";
        Transmission = "Otomatik";
        MileageText = "0";
        DailyRateText = string.Empty;
        SelectedStatusIndex = 0;
        ImagePath = null;
        PreviewBitmap = null;
    }

    /// <summary>Dosya seçiciden gelen fotoğrafı yerel Data/Images klasörüne kopyalar ve önizlemeyi günceller.</summary>
    public void ApplySelectedPhoto(string localFilePath)
    {
        var savedRelativePath = ImageStorageService.SaveVehicleImage(localFilePath);
        if (savedRelativePath is null)
        {
            FormErrorMessage = "Yalnızca geçerli görsel dosyaları (.jpg, .png, .webp) yüklenebilir.";
            return;
        }

        FormErrorMessage = string.Empty;
        ImagePath = savedRelativePath;
        PreviewBitmap = ImageStorageService.LoadBitmap(savedRelativePath);
    }

    [RelayCommand]
    private void ClearPhoto()
    {
        ImagePath = null;
        PreviewBitmap = null;
    }

    /// <summary>Form verilerini doğrular ve yeni araç ekleme ya da mevcut araç güncelleme işlemini yürütür.</summary>
    [RelayCommand]
    private async Task SaveVehicleAsync()
    {
        FormErrorMessage = string.Empty;

        if (!int.TryParse(YearText.Trim(), out var year))
        {
            FormErrorMessage = "Model yılı geçerli bir tam sayı olmalıdır.";
            return;
        }

        if (!int.TryParse(MileageText.Trim(), out var mileage))
        {
            FormErrorMessage = "Kilometre geçerli bir tam sayı olmalıdır.";
            return;
        }

        var normalizedRate = DailyRateText.Trim().Replace(',', '.');
        if (!decimal.TryParse(normalizedRate, NumberStyles.Number, CultureInfo.InvariantCulture, out var dailyRate))
        {
            FormErrorMessage = "Günlük ücret geçerli bir sayı olmalıdır.";
            return;
        }

        var status = SelectedStatusIndex switch
        {
            1 => VehicleStatus.Maintenance,
            2 => VehicleStatus.Inactive,
            _ => VehicleStatus.Available
        };

        var vehicle = new Vehicle
        {
            Id = _editingVehicleId,
            PlateNumber = PlateNumber,
            Brand = Brand,
            Model = Model,
            Year = year,
            Category = Category,
            FuelType = FuelType,
            Transmission = Transmission,
            Mileage = mileage,
            DailyRate = dailyRate,
            Status = status,
            ImagePath = ImagePath
        };

        IsBusy = true;
        try
        {
            if (IsEditMode)
            {
                var result = await _vehicleService.UpdateAsync(vehicle);
                if (!result.IsSuccess)
                {
                    FormErrorMessage = result.Message;
                    return;
                }

                await LoadVehiclesAsync();
                StartNewVehicle();
                _showNotification(result.Message, false, true);
            }
            else
            {
                var result = await _vehicleService.AddAsync(vehicle);
                if (!result.IsSuccess)
                {
                    FormErrorMessage = result.Message;
                    return;
                }

                await LoadVehiclesAsync();
                StartNewVehicle();
                _showNotification(result.Message, false, true);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SetSelectedAvailableAsync()
    {
        if (SelectedVehicle is null) return;
        await UpdateSelectedStatusAsync(VehicleStatus.Available);
    }

    [RelayCommand]
    private async Task SetSelectedMaintenanceAsync()
    {
        if (SelectedVehicle is null) return;
        await UpdateSelectedStatusAsync(VehicleStatus.Maintenance);
    }

    private async Task UpdateSelectedStatusAsync(VehicleStatus status)
    {
        if (SelectedVehicle is null) return;
        var result = await _vehicleService.UpdateStatusAsync(SelectedVehicle.Id, status);
        if (!result.IsSuccess)
        {
            _showNotification(result.Message, true, false);
            return;
        }

        await LoadVehiclesAsync();
        StartNewVehicle();
        _showNotification(result.Message, false, true);
    }

    /// <summary>Seçili aracı silmeden veya pasifleştirmeden önce ortak onay penceresini açar.</summary>
    [RelayCommand]
    private void RequestDeleteSelected()
    {
        if (SelectedVehicle is null) return;
        var target = SelectedVehicle;

        _showConfirmation(
            "Aracı Sil / Pasifleştir",
            $"{target.PlateNumber} plakalı {target.DisplayName} aracını kaldırmak istediğinize emin misiniz?\n\n(Geçmiş kiralama kaydı varsa veri bütünlüğü için pasifleştirilecektir.)",
            async () =>
            {
                var result = await _vehicleService.DeleteOrDeactivateAsync(target.Id);
                if (!result.IsSuccess)
                {
                    _showNotification(result.Message, true, false);
                    return;
                }

                await LoadVehiclesAsync();
                StartNewVehicle();
                _showNotification(result.Message, false, true);
            });
    }
}