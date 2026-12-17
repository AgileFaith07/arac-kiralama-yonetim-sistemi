using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace AracKiralamaYonetimSistemi.Models;

/// <summary>
/// Filodaki kiralanabilir araçların teknik özelliklerini, ücretini ve bakım durumunu tutan model.
/// </summary>
public class Vehicle
{
    public int Id { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Category { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public string Transmission { get; set; } = string.Empty;
    public int Mileage { get; set; }
    public string? ImagePath { get; set; }
    public decimal DailyRate { get; set; }
    public VehicleStatus Status { get; set; } = VehicleStatus.Available;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();

    [NotMapped]
    public string DisplayName => $"{Brand} {Model} ({Year})";
}