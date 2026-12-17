using System;

namespace AracKiralamaYonetimSistemi.Models;

/// <summary>
/// Araç teslim ve iade işlemlerinde personel tarafından kaydedilen tarih, kilometre ve hasar bilgisini tutar.
/// </summary>
public class RentalHandover
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public Rental? Rental { get; set; }

    public int StaffId { get; set; }
    public User? Staff { get; set; }

    public HandoverType HandoverType { get; set; }
    public DateTime HandoverDate { get; set; } = DateTime.Now;
    public int Mileage { get; set; }
    public bool HasDamage { get; set; }
    public string? DamageNotes { get; set; }
}