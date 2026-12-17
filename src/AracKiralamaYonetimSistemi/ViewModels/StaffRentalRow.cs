using System;
using System.Linq;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Personel ekranlarındaki (talep listesi, teslim/iade, günlük özet) tek bir kiralama satırını
/// müşteri, araç, tarih, ücret, gecikme ve teslim/iade özetleriyle hazır metin olarak sunar.
/// </summary>
public class StaffRentalRow
{
    public Rental Rental { get; }

    public int Id => Rental.Id;
    public string IdText => $"#{Rental.Id}";
    public RentalStatus Status => Rental.Status;
    public string StatusText => RentalStateMachine.ToDisplayText(Rental.Status);

    public string CustomerName => Rental.Customer?.FullName ?? $"Müşteri #{Rental.CustomerId}";
    public string CustomerEmail => Rental.Customer?.Email ?? string.Empty;
    public string CustomerPhone => Rental.Customer?.Phone ?? string.Empty;
    public string CustomerContact => $"{CustomerEmail} · {CustomerPhone}";

    public string VehicleTitle => Rental.Vehicle?.DisplayName ?? $"Araç #{Rental.VehicleId}";
    public string PlateNumber => Rental.Vehicle?.PlateNumber ?? string.Empty;
    public string? VehicleImagePath => Rental.Vehicle?.ImagePath;
    public int VehicleMileage => Rental.Vehicle?.Mileage ?? 0;
    public string VehicleSpecs => Rental.Vehicle is null
        ? string.Empty
        : $"{Rental.Vehicle.Category} · {Rental.Vehicle.FuelType} · {Rental.Vehicle.Transmission}";

    public string DateRangeText => $"{Rental.StartDate:dd.MM.yyyy} → {Rental.EndDate:dd.MM.yyyy}";
    public string ShortDateRangeText => $"{Rental.StartDate:dd.MM} → {Rental.EndDate:dd.MM}";
    public string RentalDaysText => $"{Rental.RentalDays} gün";
    public string DailyRateText => $"{Rental.DailyRateSnapshot:N0} ₺ / gün";
    public string TotalPriceText => $"{Rental.TotalPrice:N0} ₺";
    public string CreatedAtText => Rental.CreatedAt.ToString("dd.MM.yyyy HH:mm");

    public bool IsOverdue => Rental.IsOverdue;
    public int OverdueDays => Rental.OverdueDays;
    public decimal EstimatedLateFee => Rental.EstimatedLateFee;
    public string OverdueText => $"{Rental.OverdueDays} gün gecikme · tahmini {Rental.EstimatedLateFee:N0} ₺";

    public bool HasLateFee => Rental.LateFee > 0;
    public string LateFeeText => $"+ {Rental.LateFee:N0} ₺ gecikme ücreti";

    public string ProcessedByName => Rental.ApprovedByStaff?.FullName ?? "—";
    public bool HasRejectionReason => !string.IsNullOrWhiteSpace(Rental.RejectionReason);
    public string RejectionReasonText => $"Red nedeni: {Rental.RejectionReason}";

    public bool StartsToday => Rental.StartDate.Date == DateTime.Today;
    public string StartInfoText => Rental.StartDate.Date == DateTime.Today
        ? "Bugün teslim alınacak"
        : Rental.StartDate.Date < DateTime.Today
            ? $"Teslim {(DateTime.Today - Rental.StartDate.Date).Days} gün gecikti"
            : $"Teslim {Rental.StartDate:dd.MM.yyyy}";

    /// <summary>Teslim/iade listesinde teslim günü veya planlanan iade/gecikme bilgisini kısa metin olarak verir.</summary>
    public string HandoverInfoText => Rental.Status switch
    {
        RentalStatus.Approved => StartInfoText,
        RentalStatus.Rented when Rental.IsOverdue => $"İade {Rental.OverdueDays} gün gecikti",
        RentalStatus.Rented when Rental.EndDate.Date == DateTime.Today => "Bugün iade edilecek",
        RentalStatus.Rented => $"İade {Rental.EndDate:dd.MM.yyyy}",
        _ => string.Empty
    };

    public int PickupMileage => RentalService.GetPickupMileage(Rental);
    public bool HasPickupRecord { get; }
    public string PickupSummaryText { get; }
    public string PickupTimeText { get; }
    public bool HasReturnRecord { get; }
    public string ReturnSummaryText { get; }
    public string ReturnTimeText { get; }

    /// <summary>Teslimi bekleyen kayıtlarda "Teslim Et", aktif kiralamalarda "İade Al" metnini verir.</summary>
    public string HandoverActionText => Rental.Status == RentalStatus.Approved ? "Teslim Et" : "İade Al";

    public StaffRentalRow(Rental rental)
    {
        Rental = rental;

        var pickup = rental.Handovers
            .Where(h => h.HandoverType == HandoverType.Pickup)
            .OrderByDescending(h => h.HandoverDate)
            .FirstOrDefault();
        HasPickupRecord = pickup is not null;
        PickupTimeText = pickup is null ? string.Empty : pickup.HandoverDate.ToString("HH:mm");
        PickupSummaryText = pickup is null ? string.Empty : BuildHandoverSummary("Teslim", pickup);

        var ret = rental.Handovers
            .Where(h => h.HandoverType == HandoverType.Return)
            .OrderByDescending(h => h.HandoverDate)
            .FirstOrDefault();
        HasReturnRecord = ret is not null;
        ReturnTimeText = ret is null ? string.Empty : ret.HandoverDate.ToString("HH:mm");
        ReturnSummaryText = ret is null ? string.Empty : BuildHandoverSummary("İade", ret);
    }

    private static string BuildHandoverSummary(string label, RentalHandover handover)
    {
        var damage = handover.HasDamage ? "Hasar: Var" : "Hasar: Yok";
        var notes = string.IsNullOrWhiteSpace(handover.DamageNotes) ? string.Empty : $" ({handover.DamageNotes})";
        return $"{label}: {handover.HandoverDate:dd.MM.yyyy HH:mm} · {handover.Mileage:N0} km · {damage}{notes}";
    }
}
