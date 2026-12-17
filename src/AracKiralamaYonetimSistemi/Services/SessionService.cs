using System;
using AracKiralamaYonetimSistemi.Models;

namespace AracKiralamaYonetimSistemi.Services;

/// <summary>
/// Uygulama genelinde oturum açmış aktif kullanıcı ve rol bilgisini merkezi olarak yönetir.
/// </summary>
public class SessionService
{
    public static SessionService Instance { get; } = new();

    public User? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser is not null;

    public event Action? SessionChanged;

    /// <summary>Başarılı giriş sonrası aktif kullanıcıyı oturuma kaydeder ve arayüzü bilgilendirir.</summary>
    public void Login(User user)
    {
        CurrentUser = user;
        SessionChanged?.Invoke();
    }

    /// <summary>Aktif oturumu sonlandırır ve ekranların giriş görünümüne dönmesini tetikler.</summary>
    public void Logout()
    {
        CurrentUser = null;
        SessionChanged?.Invoke();
    }
}