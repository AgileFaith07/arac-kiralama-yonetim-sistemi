namespace AracKiralamaYonetimSistemi.Services.Interfaces;

/// <summary>
/// Servis işlemlerinin başarı durumunu ve kullanıcıya gösterilecek sonuç mesajını taşır.
/// </summary>
public record ServiceResult(bool IsSuccess, string Message)
{
    public static ServiceResult Ok(string message = "") => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}

/// <summary>
/// Veri döndüren servis işlemlerinin başarı durumu, mesaj ve sonuç nesnesini taşır.
/// </summary>
public record ServiceResult<T>(bool IsSuccess, string Message, T? Data = default)
{
    public static ServiceResult<T> Ok(T data, string message = "") => new(true, message, data);
    public static ServiceResult<T> Fail(string message) => new(false, message, default);
}