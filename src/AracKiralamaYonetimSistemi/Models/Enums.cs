namespace AracKiralamaYonetimSistemi.Models;

public enum UserRole
{
    Customer,
    Staff,
    Admin
}

public enum VehicleStatus
{
    Available,
    Maintenance,
    Inactive
}

public enum RentalStatus
{
    Pending,
    Approved,
    Rented,
    Returned,
    Rejected,
    Cancelled
}

public enum HandoverType
{
    Pickup,
    Return
}