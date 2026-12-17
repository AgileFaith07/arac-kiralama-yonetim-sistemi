using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Müşteri kayıt ekranının zorunlu alan bağlamalarını, canlı parola güçlülük göstergelerini ve kayıt komutunu yönetir.
/// </summary>
public partial class RegisterViewModel : ViewModelBase
{
    private static readonly IBrush ValidBrush = SolidColorBrush.Parse("#22C55E");
    private static readonly IBrush NeutralBrush = SolidColorBrush.Parse("#94A3B8");

    private readonly IAuthService _authService;
    private readonly Action<string> _onRegisterSuccess;
    private readonly Action _onNavigateToLogin;

    [ObservableProperty]
    private string _fullName = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _phone = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LengthRuleBrush))]
    [NotifyPropertyChangedFor(nameof(UpperRuleBrush))]
    [NotifyPropertyChangedFor(nameof(LowerRuleBrush))]
    [NotifyPropertyChangedFor(nameof(DigitRuleBrush))]
    private string _password = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PasswordMaskChar))]
    [NotifyPropertyChangedFor(nameof(PasswordToggleText))]
    private bool _isPasswordVisible;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsNotBusy => !IsBusy;
    public char PasswordMaskChar => IsPasswordVisible ? '\0' : '•';
    public string PasswordToggleText => IsPasswordVisible ? "Gizle" : "Göster";

    public IBrush LengthRuleBrush => Password.Length >= 8 ? ValidBrush : NeutralBrush;
    public IBrush UpperRuleBrush => Password.Any(char.IsUpper) ? ValidBrush : NeutralBrush;
    public IBrush LowerRuleBrush => Password.Any(char.IsLower) ? ValidBrush : NeutralBrush;
    public IBrush DigitRuleBrush => Password.Any(char.IsDigit) ? ValidBrush : NeutralBrush;

    public RegisterViewModel() : this(new AuthService(), _ => { }, () => { })
    {
    }

    public RegisterViewModel(
        IAuthService authService,
        Action<string> onRegisterSuccess,
        Action onNavigateToLogin)
    {
        _authService = authService;
        _onRegisterSuccess = onRegisterSuccess;
        _onNavigateToLogin = onNavigateToLogin;
    }

    /// <summary>Kayıt formunu doğrulayıp yeni müşteri hesabını veritabanına kaydeder.</summary>
    [RelayCommand]
    private async Task RegisterAsync()
    {
        ErrorMessage = string.Empty;
        IsBusy = true;

        try
        {
            var result = await _authService.RegisterCustomerAsync(FullName, Email, Password, Phone);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            _onRegisterSuccess(Email.Trim().ToLowerInvariant());
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordVisible = !IsPasswordVisible;
    }

    [RelayCommand]
    private void GoToLogin()
    {
        _onNavigateToLogin();
    }
}