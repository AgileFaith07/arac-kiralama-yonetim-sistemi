using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace AracKiralamaYonetimSistemi.Models;

/// <summary>
/// Müşterinin oluşturduğu kiralama talebini, rezervasyon anındaki günlük ücreti ve süreç durumunu tutar.
/// </summary>
public class Rental
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public User? Customer { get; set; }

    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int RentalDays { get; set; }
    public decimal DailyRateSnapshot { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal LateFee { get; set; }

    public RentalStatus Status { get; set; } = RentalStatus.Pending;
    public int? ApprovedByStaffId { get; set; }
    public User? ApprovedByStaff { get; set; }
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<RentalHandover> Handovers { get; set; } = new List<RentalHandover>();

    /// <summary>
    /// Planlanan bitiş tarihi geçmiş ancak henüz iade edilmemiş aktif kiralamaları tespit eder.
    /// </summary>
    [NotMapped]
    public bool IsOverdue => Status == RentalStatus.Rented && EndDate.Date < DateTime.Today;

    /// <summary>
    /// Aktif gecikmeli kiralamada planlanan iade tarihinden bugüne kadar geçen gün sayısını hesaplar.
    /// </summary>
    [NotMapped]
    public int OverdueDays => IsOverdue ? (DateTime.Today - EndDate.Date).Days : 0;

    /// <summary>
    /// Geciken gün sayısı ile rezervasyon günlük ücretini çarparak tahmini gecikme ücretini hesaplar.
    /// </summary>
    [NotMapped]
    public decimal EstimatedLateFee => OverdueDays * DailyRateSnapshot;
}