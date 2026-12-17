using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Giriş ekranının veri bağlama, parola maskeleme ve kimlik doğrulama komutlarını yönetir.
/// </summary>
public partial class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly Action<User> _onLoginSuccess;
    private readonly Action _onNavigateToRegister;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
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

    public LoginViewModel() : this(new AuthService(), _ => { }, () => { })
    {
    }

    public LoginViewModel(
        IAuthService authService,
        Action<User> onLoginSuccess,
        Action onNavigateToRegister,
        string? prefillEmail = null)
    {
        _authService = authService;
        _onLoginSuccess = onLoginSuccess;
        _onNavigateToRegister = onNavigateToRegister;

        if (!string.IsNullOrWhiteSpace(prefillEmail))
            Email = prefillEmail;
    }

    /// <summary>E-posta ve parola ile giriş işlemini asenkron olarak yürütür.</summary>
    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = string.Empty;
        IsBusy = true;

        try
        {
            var result = await _authService.LoginAsync(Email, Password);
            if (!result.IsSuccess || result.Data is null)
            {
                ErrorMessage = result.Message;
                return;
            }

            _onLoginSuccess(result.Data);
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
    private void GoToRegister()
    {
        _onNavigateToRegister();
    }
}