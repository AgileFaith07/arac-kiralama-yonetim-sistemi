using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Ana pencere çerçevesini, rol bazlı üst yatay navigasyonu, canlı tema geçişini, yardım kılavuzunu, bildirim şeridini ve onay diyaloğunu yönetir.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private readonly IAuthService _authService = new AuthService();
    private readonly IVehicleService _vehicleService = new VehicleService();
    private readonly IRentalService _rentalService = new RentalService();
    private readonly IUserManagementService _userManagementService = new UserManagementService();
    private readonly IReportService _reportService = new ReportService();
    private Action? _pendingConfirmAction;
    private CancellationTokenSource? _notificationCts;

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    [ObservableProperty]
    private string _pageTitle = "Araç Kiralama Yönetim Sistemi";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotLoggedIn))]
    private bool _isLoggedIn;

    [ObservableProperty]
    private bool _isCustomer;

    [ObservableProperty]
    private bool _isStaff;

    [ObservableProperty]
    private bool _isAdmin;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNavCustomerVehicles))]
    [NotifyPropertyChangedFor(nameof(IsNavCustomerRentals))]
    [NotifyPropertyChangedFor(nameof(IsNavStaffRequests))]
    [NotifyPropertyChangedFor(nameof(IsNavStaffHandover))]
    [NotifyPropertyChangedFor(nameof(IsNavStaffDailySummary))]
    [NotifyPropertyChangedFor(nameof(IsNavAdminFleet))]
    [NotifyPropertyChangedFor(nameof(IsNavAdminUsers))]
    [NotifyPropertyChangedFor(nameof(IsNavAdminReports))]
    private string _activeSection = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLightTheme))]
    [NotifyPropertyChangedFor(nameof(ThemeToggleLabel))]
    private bool _isDarkTheme;

    [ObservableProperty]
    private string _currentUserName = string.Empty;

    [ObservableProperty]
    private string _currentUserInitials = "?";

    [ObservableProperty]
    private string _currentRoleDisplay = string.Empty;

    [ObservableProperty]
    private bool _isNotificationVisible;

    [ObservableProperty]
    private string _notificationMessage = string.Empty;

    [ObservableProperty]
    private IBrush _notificationBackground = SolidColorBrush.Parse("#2563EB");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnyModalOpen))]
    private bool _isConfirmDialogOpen;

    [ObservableProperty]
    private string _confirmTitle = string.Empty;

    [ObservableProperty]
    private string _confirmMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnyModalOpen))]
    private bool _isHelpDialogOpen;

    public bool IsNotLoggedIn => !IsLoggedIn;
    public bool IsLightTheme => !IsDarkTheme;
    public string ThemeToggleLabel => IsDarkTheme ? "Açık Tema" : "Koyu Tema";
    public bool IsAnyModalOpen => IsConfirmDialogOpen || IsHelpDialogOpen;

    public bool IsNavCustomerVehicles => ActiveSection == "CustomerVehicles";
    public bool IsNavCustomerRentals => ActiveSection == "CustomerRentals";
    public bool IsNavStaffRequests => ActiveSection == "StaffRequests";
    public bool IsNavStaffHandover => ActiveSection == "StaffHandover";
    public bool IsNavStaffDailySummary => ActiveSection == "StaffDailySummary";
    public bool IsNavAdminFleet => ActiveSection == "AdminFleet";
    public bool IsNavAdminUsers => ActiveSection == "AdminUsers";
    public bool IsNavAdminReports => ActiveSection == "AdminReports";

    public MainWindowViewModel()
    {
        SessionService.Instance.SessionChanged += RefreshSessionState;
        RefreshSessionState();
    }

    /// <summary>Uygulama genelinde açık (Sıcak Taş) ve koyu (Mat Karbon) tema arasında anlık geçiş yapar.</summary>
    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = IsDarkTheme
                ? ThemeVariant.Dark
                : ThemeVariant.Light;
        }
    }

    /// <summary>Rol bazlı hızlı kullanım kılavuzu penceresini açar (Nielsen: Yardım ve Dokümantasyon).</summary>
    [RelayCommand]
    private void OpenHelpDialog() => IsHelpDialogOpen = true;

    [RelayCommand]
    private void CloseHelpDialog() => IsHelpDialogOpen = false;

    /// <summary>Aktif oturumdaki kullanıcı rolüne göre üst menü yetkilerini ve başlangıç ekranını günceller.</summary>
    public void RefreshSessionState()
    {
        var user = SessionService.Instance.CurrentUser;
        IsLoggedIn = user is not null;
        IsCustomer = user?.Role == UserRole.Customer;
        IsStaff = user?.Role == UserRole.Staff;
        IsAdmin = user?.Role == UserRole.Admin;
        IsHelpDialogOpen = false;

        CurrentUserName = user?.FullName ?? string.Empty;
        CurrentUserInitials = ComputeInitials(user?.FullName);
        CurrentRoleDisplay = user?.Role switch
        {
            UserRole.Customer => "Müşteri",
            UserRole.Staff => "Personel",
            UserRole.Admin => "Yönetici",
            _ => string.Empty
        };

        if (!IsLoggedIn)
        {
            ActiveSection = string.Empty;
            OpenLoginView();
            return;
        }

        if (IsCustomer) NavigateCustomerVehicles();
        else if (IsStaff) NavigateStaffRequests();
        else if (IsAdmin) NavigateAdminFleet();
    }

    /// <summary>Giriş ekranını açar ve başarılı girişte oturumu başlatır.</summary>
    private void OpenLoginView(string? prefillEmail = null)
    {
        PageTitle = "Giriş Yap";
        CurrentPage = new LoginViewModel(
            _authService,
            onLoginSuccess: user =>
            {
                SessionService.Instance.Login(user);
                ShowNotification($"Hoş geldiniz, {user.FullName}!", isSuccess: true);
            },
            onNavigateToRegister: OpenRegisterView,
            prefillEmail: prefillEmail);
    }

    /// <summary>Yeni müşteri kayıt ekranını açar.</summary>
    private void OpenRegisterView()
    {
        PageTitle = "Yeni Müşteri Kaydı";
        CurrentPage = new RegisterViewModel(
            _authService,
            onRegisterSuccess: email =>
            {
                OpenLoginView(email);
                ShowNotification("Kayıt başarıyla tamamlandı! E-posta ve parolanızla giriş yapabilirsiniz.", isSuccess: true);
            },
            onNavigateToLogin: () => OpenLoginView());
    }

    /// <summary>Sağ altta otomatik kapanan bildirim (toast) gösterir (Nielsen: Sistem Durumunun Görünürlüğü).</summary>
    public void ShowNotification(string message, bool isError = false, bool isSuccess = false)
    {
        _notificationCts?.Cancel();
        _notificationCts = new CancellationTokenSource();
        var token = _notificationCts.Token;

        NotificationMessage = message;
        NotificationBackground = isError
            ? SolidColorBrush.Parse("#DC2626")
            : isSuccess
                ? SolidColorBrush.Parse("#16A34A")
                : SolidColorBrush.Parse("#2563EB");
        IsNotificationVisible = true;

        var durationMs = isError ? 6000 : 4000;
        _ = Task.Delay(durationMs, token).ContinueWith(t =>
        {
            if (!t.IsCanceled)
                Dispatcher.UIThread.Post(() => IsNotificationVisible = false);
        }, TaskScheduler.Default);
    }

    [RelayCommand]
    private void DismissNotification()
    {
        _notificationCts?.Cancel();
        IsNotificationVisible = false;
    }

    /// <summary>Kritik işlemler öncesi kullanıcıdan onay alır (Nielsen: Hataları Önleme).</summary>
    public void ShowConfirmation(string title, string message, Action onConfirm)
    {
        ConfirmTitle = title;
        ConfirmMessage = message;
        _pendingConfirmAction = onConfirm;
        IsConfirmDialogOpen = true;
    }

    [RelayCommand]
    private void ConfirmDialogAccept()
    {
        var action = _pendingConfirmAction;
        _pendingConfirmAction = null;
        IsConfirmDialogOpen = false;
        action?.Invoke();
    }

    [RelayCommand]
    private void ConfirmDialogCancel()
    {
        _pendingConfirmAction = null;
        IsConfirmDialogOpen = false;
    }

    [RelayCommand]
    private void NavigateCustomerVehicles()
    {
        if (!IsCustomer) return;
        ActiveSection = "CustomerVehicles";
        PageTitle = "Araç Filosu";
        CurrentPage = new CustomerVehiclesViewModel(_vehicleService, OpenCustomerVehicleDetail);
    }

    /// <summary>Seçilen aracın detay, tarih seçimi ve kiralama talebi oluşturma ekranını açar.</summary>
    private void OpenCustomerVehicleDetail(Vehicle vehicle)
    {
        if (!IsCustomer) return;
        ActiveSection = "CustomerVehicles";
        PageTitle = $"Araç Detay · {vehicle.DisplayName}";
        CurrentPage = new CustomerVehicleDetailViewModel(
            vehicle,
            _rentalService,
            onGoBack: NavigateCustomerVehicles,
            onRequestCreated: NavigateCustomerRentals,
            showNotification: ShowNotification);
    }

    [RelayCommand]
    private void NavigateCustomerRentals()
    {
        if (!IsCustomer) return;
        ActiveSection = "CustomerRentals";
        PageTitle = "Kiralamalarım ve Geçmiş";
        CurrentPage = new CustomerRentalsViewModel(_rentalService, ShowNotification, ShowConfirmation);
    }

    [RelayCommand]
    private void NavigateStaffRequests()
    {
        if (!IsStaff) return;
        ActiveSection = "StaffRequests";
        PageTitle = "Kiralama Talepleri";
        CurrentPage = new StaffRequestsViewModel(_rentalService, ShowNotification, ShowConfirmation, rentalId => OpenStaffHandover(rentalId));
    }

    [RelayCommand]
    private void NavigateStaffHandover() => OpenStaffHandover(null);

    /// <summary>Teslim ve iade ekranını açar; kiralama numarası verilirse o kaydı seçili getirir.</summary>
    private void OpenStaffHandover(int? rentalId)
    {
        if (!IsStaff) return;
        ActiveSection = "StaffHandover";
        PageTitle = "Araç Teslim ve İade";
        CurrentPage = new StaffHandoverViewModel(_rentalService, ShowNotification, ShowConfirmation, rentalId);
    }

    [RelayCommand]
    private void NavigateStaffDailySummary()
    {
        if (!IsStaff) return;
        ActiveSection = "StaffDailySummary";
        PageTitle = "Günlük İşlem Özeti";
        CurrentPage = new StaffDailySummaryViewModel(_reportService, rentalId => OpenStaffHandover(rentalId));
    }

    [RelayCommand]
    private void NavigateAdminFleet()
    {
        if (!IsAdmin) return;
        ActiveSection = "AdminFleet";
        PageTitle = "Araç Filosu Yönetimi";
        CurrentPage = new AdminFleetViewModel(_vehicleService, ShowNotification, ShowConfirmation);
    }

    [RelayCommand]
    private void NavigateAdminUsers()
    {
        if (!IsAdmin) return;
        ActiveSection = "AdminUsers";
        PageTitle = "Kullanıcı Yönetimi";
        CurrentPage = new AdminUsersViewModel(_userManagementService, ShowNotification, ShowConfirmation);
    }

    [RelayCommand]
    private void NavigateAdminReports()
    {
        if (!IsAdmin) return;
        ActiveSection = "AdminReports";
        PageTitle = "Raporlar ve Analizler";
        CurrentPage = new AdminReportsViewModel(_reportService);
    }

    [RelayCommand]
    private void RequestLogout()
    {
        ShowConfirmation(
            "Oturumu Kapat",
            "Hesabınızdan çıkış yapmak istediğinize emin misiniz?",
            () =>
            {
                SessionService.Instance.Logout();
                ShowNotification("Oturumunuz güvenle kapatıldı.", isSuccess: true);
            });
    }

    private static string ComputeInitials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "?";

        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0][..1].ToUpper(TrCulture);

        return $"{parts[0][0]}{parts[^1][0]}".ToUpper(TrCulture);
    }
}