using System;
using System.Collections.Generic;

namespace AracKiralamaYonetimSistemi.Models;

/// <summary>
/// Müşteri, araç kiralama personeli ve yönetici hesaplarını temsil eden kullanıcı modeli.
/// </summary>
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
    public ICollection<RentalHandover> Handovers { get; set; } = new List<RentalHandover>();
}