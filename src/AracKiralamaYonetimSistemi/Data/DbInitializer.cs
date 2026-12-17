using System;
using System.Collections.Generic;
using System.Linq;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;

namespace AracKiralamaYonetimSistemi.Data;

/// <summary>
/// Uygulama ilk açıldığında SQLite şemasını oluşturur ve 4 demo hesap, 21 Alvero aracı ile örnek kiralama verilerini yükler.
/// </summary>
public static class DbInitializer
{
    private const string AssetPrefix = "avares://AracKiralamaYonetimSistemi/Assets/Vehicles/";

    /// <summary>Veritabanını oluşturur ve eksik başlangıç verilerini (seed data) tek seferlik olarak ekler.</summary>
    public static void Initialize()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        SeedUsers(db);
        SeedVehicles(db);
        SeedRentalsAndHandovers(db);
    }

    private static void SeedUsers(AppDbContext db)
    {
        var demoUsers = new List<(string FullName, string Email, string Password, string Phone, UserRole Role)>
        {
            ("Sistem Yöneticisi", "admin@arackiralama.com", "Admin123!", "0530 100 00 01", UserRole.Admin),
            ("Ahmet Yılmaz", "personel@arackiralama.com", "Personel123!", "0530 100 00 02", UserRole.Staff),
            ("Zeynep Demir", "zeynep@arackiralama.com", "Musteri123!", "0532 456 78 90", UserRole.Customer),
            ("Mehmet Kaya", "mehmet@arackiralama.com", "Musteri123!", "0533 987 65 43", UserRole.Customer)
        };

        var added = false;
        foreach (var item in demoUsers)
        {
            if (db.Users.Any(u => u.Email.ToLower() == item.Email))
                continue;

            db.Users.Add(new User
            {
                FullName = item.FullName,
                Email = item.Email,
                PasswordHash = PasswordHasher.Hash(item.Password),
                Phone = item.Phone,
                Role = item.Role,
                IsActive = true,
                CreatedAt = DateTime.Now.AddDays(-15)
            });
            added = true;
        }

        if (added)
            db.SaveChanges();
    }

    private static void SeedVehicles(AppDbContext db)
    {
        if (db.Vehicles.Any())
            return;

        var vehicles = new List<Vehicle>
        {
            new() { PlateNumber = "34 ALV 001", Brand = "Fiat", Model = "Egea", Year = 2024, Category = "Sedan", FuelType = "Dizel", Transmission = "Manuel", Mileage = 24500, DailyRate = 1250m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "fiat_egea.jpeg" },
            new() { PlateNumber = "34 ALV 002", Brand = "Renault", Model = "Clio", Year = 2024, Category = "Hatchback", FuelType = "Benzin", Transmission = "Manuel", Mileage = 18200, DailyRate = 1350m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "renault_clio.jpeg" },
            new() { PlateNumber = "34 ALV 003", Brand = "Hyundai", Model = "i20", Year = 2024, Category = "Hatchback", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 31400, DailyRate = 1450m, Status = VehicleStatus.Inactive, ImagePath = AssetPrefix + "hyundai_i20.jpeg" },
            new() { PlateNumber = "34 ALV 004", Brand = "Dacia", Model = "Duster", Year = 2024, Category = "Crossover", FuelType = "LPG", Transmission = "Manuel", Mileage = 29100, DailyRate = 1600m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "dacia_duster.jpeg" },
            new() { PlateNumber = "34 ALV 005", Brand = "Renault", Model = "Megane", Year = 2024, Category = "Sedan", FuelType = "Dizel", Transmission = "Otomatik", Mileage = 22800, DailyRate = 1650m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "renault_megane.jpeg" },
            new() { PlateNumber = "34 ALV 006", Brand = "Ford", Model = "Tourneo Courier", Year = 2024, Category = "Ticari", FuelType = "Dizel", Transmission = "Manuel", Mileage = 34200, DailyRate = 1750m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "ford_tourneo_courier.jpeg" },
            new() { PlateNumber = "34 ALV 007", Brand = "Toyota", Model = "Corolla", Year = 2025, Category = "Sedan", FuelType = "Hibrit", Transmission = "Otomatik", Mileage = 12400, DailyRate = 1850m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "toyota_corolla.jpeg" },
            new() { PlateNumber = "34 ALV 008", Brand = "Honda", Model = "Civic", Year = 2024, Category = "Sedan", FuelType = "LPG", Transmission = "Otomatik", Mileage = 19700, DailyRate = 1900m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "honda_civic.jpeg" },
            new() { PlateNumber = "34 ALV 009", Brand = "Volkswagen", Model = "Golf", Year = 2025, Category = "Hatchback", FuelType = "Hibrit", Transmission = "Otomatik", Mileage = 11300, DailyRate = 1950m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "vw_golf.jpeg" },
            new() { PlateNumber = "34 ALV 010", Brand = "Peugeot", Model = "2008", Year = 2025, Category = "Crossover", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 15600, DailyRate = 2150m, Status = VehicleStatus.Maintenance, ImagePath = AssetPrefix + "peugeot_2008.jpeg" },
            new() { PlateNumber = "34 ALV 011", Brand = "Toyota", Model = "C-HR", Year = 2025, Category = "Crossover", FuelType = "Hibrit", Transmission = "Otomatik", Mileage = 9800, DailyRate = 2300m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "toyota_chr.jpeg" },
            new() { PlateNumber = "34 ALV 012", Brand = "Volkswagen", Model = "Passat", Year = 2023, Category = "Sedan", FuelType = "Dizel", Transmission = "Otomatik", Mileage = 41500, DailyRate = 2450m, Status = VehicleStatus.Maintenance, ImagePath = AssetPrefix + "vw_passat.jpeg" },
            new() { PlateNumber = "34 ALV 013", Brand = "Hyundai", Model = "Tucson", Year = 2025, Category = "SUV", FuelType = "Hibrit", Transmission = "Otomatik", Mileage = 14100, DailyRate = 2750m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "hyundai_tucson.jpeg" },
            new() { PlateNumber = "34 ALV 014", Brand = "TOGG", Model = "T10F", Year = 2025, Category = "Sedan", FuelType = "Elektrik", Transmission = "Otomatik", Mileage = 6200, DailyRate = 2900m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "togg_t10f.jpeg" },
            new() { PlateNumber = "34 ALV 015", Brand = "Volkswagen", Model = "Tiguan", Year = 2025, Category = "SUV", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 10900, DailyRate = 3100m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "vw_tiguan.jpeg" },
            new() { PlateNumber = "34 ALV 016", Brand = "Mercedes-Benz", Model = "Vito", Year = 2025, Category = "Ticari", FuelType = "Dizel", Transmission = "Otomatik", Mileage = 17800, DailyRate = 4100m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "mercedes_vito.jpeg" },
            new() { PlateNumber = "34 ALV 017", Brand = "Tesla", Model = "Model 3", Year = 2025, Category = "Lüks", FuelType = "Elektrik", Transmission = "Otomatik", Mileage = 8400, DailyRate = 4200m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "tesla_model3.jpeg" },
            new() { PlateNumber = "34 ALV 018", Brand = "BMW", Model = "320i", Year = 2025, Category = "Lüks", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 9500, DailyRate = 4400m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "bmw_320i.jpeg" },
            new() { PlateNumber = "34 ALV 019", Brand = "Mercedes-Benz", Model = "E200", Year = 2025, Category = "Lüks", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 7100, DailyRate = 5400m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "mercedes_e200.jpeg" },
            new() { PlateNumber = "34 ALV 020", Brand = "BMW", Model = "M4 CSL", Year = 2025, Category = "Lüks", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 3200, DailyRate = 7500m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "bmw_m4_csl.jpeg" },
            new() { PlateNumber = "34 ALV 021", Brand = "Maserati", Model = "Ghibli", Year = 2025, Category = "Lüks", FuelType = "Benzin", Transmission = "Otomatik", Mileage = 4600, DailyRate = 8200m, Status = VehicleStatus.Available, ImagePath = AssetPrefix + "maserati_ghibli.jpeg" }
        };

        db.Vehicles.AddRange(vehicles);
        db.SaveChanges();
    }

    private static void SeedRentalsAndHandovers(AppDbContext db)
    {
        if (db.Rentals.Any())
            return;

        var staff = db.Users.FirstOrDefault(u => u.Email == "personel@arackiralama.com");
        var zeynep = db.Users.FirstOrDefault(u => u.Email == "zeynep@arackiralama.com");
        var mehmet = db.Users.FirstOrDefault(u => u.Email == "mehmet@arackiralama.com");

        if (staff is null || zeynep is null || mehmet is null)
            return;

        Vehicle? FindByPlate(string plate) => db.Vehicles.FirstOrDefault(v => v.PlateNumber == plate);

        var bmw320 = FindByPlate("34 ALV 018");
        var corolla = FindByPlate("34 ALV 007");
        var tucson = FindByPlate("34 ALV 013");
        var tesla = FindByPlate("34 ALV 017");
        var megane = FindByPlate("34 ALV 005");
        var mercedesE = FindByPlate("34 ALV 019");
        var maserati = FindByPlate("34 ALV 021");

        if (bmw320 is null || corolla is null || tucson is null || tesla is null ||
            megane is null || mercedesE is null || maserati is null)
            return;

        var today = DateTime.Today;

        // 1) Beklemede (Zeynep - BMW 320i)
        var rPending1 = new Rental
        {
            CustomerId = zeynep.Id, VehicleId = bmw320.Id,
            StartDate = today.AddDays(2), EndDate = today.AddDays(5), RentalDays = 3,
            DailyRateSnapshot = bmw320.DailyRate, TotalPrice = 3 * bmw320.DailyRate,
            Status = RentalStatus.Pending, CreatedAt = DateTime.Now.AddHours(-3), UpdatedAt = DateTime.Now.AddHours(-3)
        };

        // 2) Beklemede - Çakışan 2. talep (Mehmet - BMW 320i -> Onayda çakışma testi için hazır!)
        var rPendingConflict = new Rental
        {
            CustomerId = mehmet.Id, VehicleId = bmw320.Id,
            StartDate = today.AddDays(3), EndDate = today.AddDays(6), RentalDays = 3,
            DailyRateSnapshot = bmw320.DailyRate, TotalPrice = 3 * bmw320.DailyRate,
            Status = RentalStatus.Pending, CreatedAt = DateTime.Now.AddHours(-1), UpdatedAt = DateTime.Now.AddHours(-1)
        };

        // 3) Onaylandı - Bugün teslimi beklenen (Zeynep - Toyota Corolla)
        var rApprovedToday = new Rental
        {
            CustomerId = zeynep.Id, VehicleId = corolla.Id,
            StartDate = today, EndDate = today.AddDays(4), RentalDays = 4,
            DailyRateSnapshot = corolla.DailyRate, TotalPrice = 4 * corolla.DailyRate,
            Status = RentalStatus.Approved, ApprovedByStaffId = staff.Id,
            CreatedAt = DateTime.Now.AddDays(-2), UpdatedAt = DateTime.Now.AddDays(-1)
        };

        // 4) Kiralandı - Bugün teslim edilen aktif (Mehmet - Hyundai Tucson)
        var rRentedToday = new Rental
        {
            CustomerId = mehmet.Id, VehicleId = tucson.Id,
            StartDate = today, EndDate = today.AddDays(3), RentalDays = 3,
            DailyRateSnapshot = tucson.DailyRate, TotalPrice = 3 * tucson.DailyRate,
            Status = RentalStatus.Rented, ApprovedByStaffId = staff.Id,
            CreatedAt = DateTime.Now.AddDays(-3), UpdatedAt = DateTime.Now.AddHours(-4)
        };

        // 5) Kiralandı + GECİKMİŞ (Zeynep - Tesla Model 3, 2 gün gecikmeli!)
        var rOverdue = new Rental
        {
            CustomerId = zeynep.Id, VehicleId = tesla.Id,
            StartDate = today.AddDays(-5), EndDate = today.AddDays(-2), RentalDays = 3,
            DailyRateSnapshot = tesla.DailyRate, TotalPrice = 3 * tesla.DailyRate,
            Status = RentalStatus.Rented, ApprovedByStaffId = staff.Id,
            CreatedAt = DateTime.Now.AddDays(-6), UpdatedAt = DateTime.Now.AddDays(-5)
        };

        // 6) İade Edildi - Bugün iade edilen (Mehmet - Renault Megane)
        var rReturnedToday = new Rental
        {
            CustomerId = mehmet.Id, VehicleId = megane.Id,
            StartDate = today.AddDays(-4), EndDate = today, RentalDays = 4,
            DailyRateSnapshot = megane.DailyRate, TotalPrice = 4 * megane.DailyRate,
            Status = RentalStatus.Returned, ApprovedByStaffId = staff.Id,
            CreatedAt = DateTime.Now.AddDays(-5), UpdatedAt = DateTime.Now.AddHours(-2)
        };

        // 7) İade Edildi - Geçen hafta 1 gün gecikmeli tamamlanan (Zeynep - Mercedes E200 + LateFee)
        var rReturnedWithLateFee = new Rental
        {
            CustomerId = zeynep.Id, VehicleId = mercedesE.Id,
            StartDate = today.AddDays(-10), EndDate = today.AddDays(-7), RentalDays = 3,
            DailyRateSnapshot = mercedesE.DailyRate, TotalPrice = 3 * mercedesE.DailyRate,
            LateFee = mercedesE.DailyRate,
            Status = RentalStatus.Returned, ApprovedByStaffId = staff.Id,
            CreatedAt = DateTime.Now.AddDays(-12), UpdatedAt = DateTime.Now.AddDays(-6)
        };

        // 8) Reddedildi (Mehmet - Maserati Ghibli)
        var rRejected = new Rental
        {
            CustomerId = mehmet.Id, VehicleId = maserati.Id,
            StartDate = today.AddDays(1), EndDate = today.AddDays(3), RentalDays = 2,
            DailyRateSnapshot = maserati.DailyRate, TotalPrice = 2 * maserati.DailyRate,
            Status = RentalStatus.Rejected, ApprovedByStaffId = staff.Id,
            RejectionReason = "Lüks segment için ek ehliyet yılı şartı sağlanmadı.",
            CreatedAt = DateTime.Now.AddDays(-1), UpdatedAt = DateTime.Now.AddHours(-5)
        };

        db.Rentals.AddRange(rPending1, rPendingConflict, rApprovedToday, rRentedToday, rOverdue, rReturnedToday, rReturnedWithLateFee, rRejected);
        db.SaveChanges();

        // Teslim & İade Kayıtları (RentalHandovers)
        db.RentalHandovers.AddRange(
            new RentalHandover { RentalId = rRentedToday.Id, StaffId = staff.Id, HandoverType = HandoverType.Pickup, HandoverDate = DateTime.Now.AddHours(-4), Mileage = tucson.Mileage, HasDamage = false, DamageNotes = "Temiz teslim edildi." },
            new RentalHandover { RentalId = rOverdue.Id, StaffId = staff.Id, HandoverType = HandoverType.Pickup, HandoverDate = today.AddDays(-5).AddHours(10), Mileage = tesla.Mileage, HasDamage = false, DamageNotes = "Sorunsuz teslim edildi." },
            new RentalHandover { RentalId = rReturnedToday.Id, StaffId = staff.Id, HandoverType = HandoverType.Pickup, HandoverDate = today.AddDays(-4).AddHours(9), Mileage = megane.Mileage - 420, HasDamage = false, DamageNotes = "Hasarsız teslim." },
            new RentalHandover { RentalId = rReturnedToday.Id, StaffId = staff.Id, HandoverType = HandoverType.Return, HandoverDate = DateTime.Now.AddHours(-2), Mileage = megane.Mileage, HasDamage = false, DamageNotes = "Hasarsız iade alındı." },
            new RentalHandover { RentalId = rReturnedWithLateFee.Id, StaffId = staff.Id, HandoverType = HandoverType.Pickup, HandoverDate = today.AddDays(-10).AddHours(11), Mileage = mercedesE.Mileage - 680, HasDamage = false },
            new RentalHandover { RentalId = rReturnedWithLateFee.Id, StaffId = staff.Id, HandoverType = HandoverType.Return, HandoverDate = today.AddDays(-6).AddHours(14), Mileage = mercedesE.Mileage, HasDamage = true, DamageNotes = "Ön sağ jantta hafif çizik tespit edildi." }
        );
        db.SaveChanges();
    }
}