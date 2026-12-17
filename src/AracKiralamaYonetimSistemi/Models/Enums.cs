namespace AracKiralamaYonetimSistemi.Models;

/// <summary>
/// Sistemdeki yetkilendirme rollerini tanımlar (Müşteri, Personel, Yönetici).
/// </summary>
public enum UserRole
{
    Customer,
    Staff,
    Admin
}

/// <summary>
/// Araçların kiralanabilirlik, bakım ve pasiflik durumlarını temsil eder.
/// </summary>
public enum VehicleStatus
{
    Available,
    Maintenance,
    Inactive
}

/// <summary>
/// Kiralama talebinin yaşam döngüsü aşamalarını belirtir.
/// </summary>
public enum RentalStatus
{
    Pending,
    Approved,
    Rented,
    Returned,
    Rejected,
    Cancelled
}

/// <summary>
/// Araç devir teslim kaydının teslim alma mı yoksa iade alma mı olduğunu belirtir.
/// </summary>
public enum HandoverType
{
    Pickup,
    Return
}