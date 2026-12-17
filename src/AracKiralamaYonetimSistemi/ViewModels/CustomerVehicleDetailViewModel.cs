using System;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Müşteri araç detay, tarih aralığı seçimi, otomatik gün/ücret hesaplama ve kiralama talebi oluşturma ekranını yönetir.
/// </summary>
public partial class CustomerVehicleDetailViewModel : ViewModelBase
{
    private readonly IRentalService _rentalService;
    private readonly Action _onGoBack;
    private readonly Action _onRequestCreated;
    private readonly Action<string, bool, bool> _showNotification;

    public Vehicle Vehicle { get; }
    public Bitmap? VehicleImage { get; }
    public DateTime MinSelectableDate => DateTime.Today;
    public bool IsVehicleAvailable => Vehicle.Status == VehicleStatus.Available;
    public bool IsVehicleUnavailable => !IsVehicleAvailable;

    [ObservableProperty]
    private DateTime? _startDate = DateTime.Today.AddDays(1);

    [ObservableProperty]
    private DateTime? _endDate = DateTime.Today.AddDays(3);

    [ObservableProperty]
    private int _rentalDays;

    [ObservableProperty]
    private string _rentalDaysText = string.Empty;

    [ObservableProperty]
    private decimal _estimatedTotalPrice;

    [ObservableProperty]
    private string _estimatedTotalText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSubmitRequest))]
    private bool _isDateRangeValid;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSubmitRequest))]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool CanSubmitRequest => IsVehicleAvailable && IsDateRangeValid && !IsBusy;

    public CustomerVehicleDetailViewModel() : this(
        new Vehicle { Brand = "Alvero", Model = "Örnek Araç", Year = 2025, DailyRate = 1850m, PlateNumber = "34 ALV 000", Category = "Sedan", FuelType = "Hibrit", Transmission = "Otomatik" },
        null!,
        () => { },
        () => { },
        (_, _, _) => { })
    {
    }

    public CustomerVehicleDetailViewModel(
        Vehicle vehicle,
        IRentalService rentalService,
        Action onGoBack,
        Action onRequestCreated,
        Action<string, bool, bool> showNotification)
    {
        Vehicle = vehicle;
        _rentalService = rentalService;
        _onGoBack = onGoBack;
        _onRequestCreated = onRequestCreated;
        _showNotification = showNotification;

        VehicleImage = ImageStorageService.LoadBitmap(vehicle.ImagePath, decodeWidth: 960);
        RecalculateQuote();
    }

    partial void OnStartDateChanged(DateTime? value) => RecalculateQuote();
    partial void OnEndDateChanged(DateTime? value) => RecalculateQuote();

    /// <summary>Tarih kuralını kontrol eder; bitiş günü hariç gün sayısını ve toplam ücreti canlı hesaplar.</summary>
    private void RecalculateQuote()
    {
        ErrorMessage = string.Empty;

        if (!IsVehicleAvailable)
        {
            IsDateRangeValid = false;
            RentalDays = 0;
            RentalDaysText = "Araç bakımda / pasif";
            EstimatedTotalPrice = 0;
            EstimatedTotalText = "—";
            ErrorMessage = "Bu araç seçilen tarih aralığında müsait değildir.";
            return;
        }

        if (StartDate is null || EndDate is null)
        {
            IsDateRangeValid = false;
            RentalDays = 0;
            RentalDaysText = "Tarih seçiniz";
            EstimatedTotalPrice = 0;
            EstimatedTotalText = "—";
            return;
        }

        var start = StartDate.Value.Date;
        var end = EndDate.Value.Date;

        if (start < DateTime.Today)
        {
            IsDateRangeValid = false;
            RentalDays = 0;
            RentalDaysText = "Geçersiz tarih";
            EstimatedTotalPrice = 0;
            EstimatedTotalText = "—";
            ErrorMessage = "Başlangıç tarihi geçmiş bir tarih olamaz.";
            return;
        }

        if (end <= start)
        {
            IsDateRangeValid = false;
            RentalDays = 0;
            RentalDaysText = "Geçersiz tarih aralığı";
            EstimatedTotalPrice = 0;
            EstimatedTotalText = "—";
            ErrorMessage = "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";
            return;
        }

        RentalDays = (end - start).Days;
        EstimatedTotalPrice = RentalDays * Vehicle.DailyRate;
        RentalDaysText = $"{RentalDays} gün (bitiş günü hariç)";
        EstimatedTotalText = $"{EstimatedTotalPrice:N0} ₺";
        IsDateRangeValid = true;
    }

    /// <summary>Seçilen tarih aralığı için müsaitliği kontrol ederek yeni kiralama talebi oluşturur.</summary>
    [RelayCommand]
    private async Task SubmitRequestAsync()
    {
        RecalculateQuote();
        if (!CanSubmitRequest || StartDate is null || EndDate is null)
            return;

        var currentUser = SessionService.Instance.CurrentUser;
        if (currentUser is null)
        {
            ErrorMessage = "Talep oluşturmak için oturum açmanız gerekir.";
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _rentalService.CreateRequestAsync(
                currentUser.Id,
                Vehicle.Id,
                StartDate.Value.Date,
                EndDate.Value.Date);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                _showNotification(result.Message, true, false);
                return;
            }

            _showNotification(result.Message, false, true);
            _onRequestCreated();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _onGoBack();
    }
}