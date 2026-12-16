# Araç Kiralama Yönetim Sistemi

> **Kırklareli Üniversitesi — Yazılım Mühendisliği Bölümü**  
> **Ders:** Görsel Programlama (Güz 2026 Dönem Projesi)  
> **Ekip:** Grup 5 (2 Kişilik Ekip)  
> **Son Teslim Tarihi:** 20 Aralık 2026, Saat 23:59

Anlık görev ve faz takibi için 👉 **[YAPILACAKLAR.md](./YAPILACAKLAR.md)** dosyasına bakın.

---

## 1. Projenin Amacı

Bu masaüstü uygulaması;
- **Müşterilerin** kiralanabilir araçları filtreleyip inceleyebilmesini, tarih aralığı seçerek otomatik ücret hesabı ile kiralama talebi oluşturabilmesini ve talep süreçlerini takip edebilmesini,
- **Araç Kiralama Personelinin** gelen talepleri onaylama/reddetme, araç teslim ve iade (kilometre ve hasar kaydı) ile günlük işlem özetini yönetebilmesini,
- **Yöneticilerin** araç filosunu, kullanıcı/rol yetkilerini ve dönemsel istatistiksel raporları (tablo + grafik) yönetebilmesini amaçlar.

---

## 2. Teknoloji Yığını ve Mimari Kararlar

| Katman | Seçim | Açıklama |
| :--- | :--- | :--- |
| **Dil & Platform** | **C# / .NET 8** | Zorunlu hedef platform (`net8.0`) |
| **Arayüz (UI)** | **Avalonia UI 11** | `FluentTheme`, `Avalonia.Controls.DataGrid` |
| **Mimari** | **MVVM** | `CommunityToolkit.Mvvm` (`[ObservableProperty]`, `[RelayCommand]`, `ICommand`, Data Binding) |
| **Veritabanı** | **EF Core + SQLite** | `Microsoft.EntityFrameworkCore.Sqlite` — ilk açılışta otomatik şema + örnek veri (seed) |
| **Grafikler** | **KPI Kartları + LiveCharts2 + DataGrid** | `LiveChartsCore.SkiaSharpView.Avalonia` *(gerekirse saf XAML grafik yedeği)* |
| **Güvenlik** | **PBKDF2 Şifre Hashleme** | .NET 8 yerleşik `Rfc2898DeriveBytes` + rol bazlı erişim kontrolü (RBAC) |
| **Gecikme Ücreti** | **Dahil (Ayrı Gösterimli)** | `Geciken Gün × Günlük Ücret` (`LateFee` alanında ana gelirden ayrı hesaplanır) |

---

## 3. Kullanıcı Rolleri ve Temel Ekranlar

1. **Ortak — Giriş ve Kayıt Ekranı:** E-posta + şifre ile giriş; Ad-Soyad, E-posta, Şifre, Telefon ile müşteri kaydı.
2. **Müşteri Arayüzü:**
   - Araç listesi, **6 kriterli filtreleme** (Marka, Model, Kategori, Yakıt, Vites, Günlük Ücret) ve hızlı arama çubuğu
   - Araç detay ekranı (fotoğraf, özellikler, günlük ücret, müsaitlik)
   - Tarih seçimi, otomatik gün/ücret hesaplama ve kiralama talebi oluşturma
   - Kiralama takip/geçmiş ekranı ve yalnızca `Beklemede` durumundaki talepleri iptal etme
3. **Araç Kiralama Personeli Arayüzü:**
   - Kiralama talep listesi (müşteri bilgileriyle birlikte) ve onay/red işlemleri
   - Araç teslim ve iade ekranı (teslim/iade tarihi, kilometre, hasar bilgisi, gecikme uyarısı)
   - Günlük işlem özeti (bugün teslim edilen, bugün iade edilen, teslimi beklenen, iadesi geciken araçlar)
4. **Yönetici Arayüzü:**
   - Araç filosu yönetimi (10 alanla ekleme, düzenleme, silme/pasifleştirme, bakım durumu)
   - Kullanıcı yönetimi (personel ekleme/kaldırma, müşteri listeleme, rol atama)
   - Raporlar ve analizler (günlük/haftalık/aylık kiralama sayıları, tamamlanan toplam gelir, gecikme geliri, en çok kiralanan araçlar & kategoriler, gecikmiş iadeler)

---

## 4. Kritik İş Kuralları ve Zorunlu Hata Mesajları

### Birebir Kullanılacak Hata Mesajları
- **Zorunlu alan:** `"Ad-soyad alanı boş bırakılamaz."` *(diğer zorunlu alanlar için benzer net uyarılar)*
- **Parola güçlülüğü:** `"Parola en az 8 karakter olmalı ve bir büyük harf, bir küçük harf ile bir sayı içermelidir."`
- **Araç müsaitliği / tarih çakışması:** `"Bu araç seçilen tarih aralığında müsait değildir."`

### Temel Hesaplama ve Durum Kuralları
- **Süre & Ücret:** `Gün Sayısı = (Bitiş Tarihi - Başlangıç Tarihi)` *(bitiş günü hariç)*; `Toplam Ücret = Gün Sayısı × Rezervasyon Anındaki Günlük Ücret (DailyRateSnapshot)`.
- **Tarih Doğrulama:** Başlangıç tarihi geçmişte olamaz; bitiş tarihi başlangıç tarihine eşit veya önce olamaz.
- **Çakışma Kuralı:** `Onaylandı` veya `Kiralandı` durumundaki kayıtlarla `[Start, End)` çakışması engellenir (`yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis`). Bakımda/pasif araç kiralanamaz. **Onay sırasında müsaitlik yeniden kontrol edilir.**
- **Durum Makinesi:**
  - `Beklemede` → `Onaylandı` *(Personel)* | `Reddedildi` *(Personel)* | `İptal Edildi` *(Müşteri)*
  - `Onaylandı` → `Kiralandı` *(Personel — Teslim: tarih, km, hasar)*
  - `Kiralandı` → `İade Edildi` *(Personel — İade: tarih, km ≥ teslim km, hasar)*
  - Geçersiz tüm durum geçişleri engellenir. Planlanan bitişi geçen aktif kiralamalar **Gecikmiş** olarak gösterilir ve gecikmiş araç yeniden teslim edilmez.
- **Araç & Kilometre:** Plaka benzersiz (`UNIQUE`), günlük ücret pozitif (`> 0`), iade kilometresi teslim kilometresinden düşük olamaz. Araç fotoğrafı yerel `Data/Images/` klasörüne kopyalanarak taşınabilir göreceli yolla saklanır.

---

## 5. Veritabanı Şeması (4 Tablo — SQLite)

1. **`Users`:** `Id`, `FullName`, `Email (UNIQUE)`, `PasswordHash`, `Phone`, `Role`, `IsActive`, `CreatedAt`
2. **`Vehicles`:** `Id`, `PlateNumber (UNIQUE)`, `Brand`, `Model`, `Year`, `Category`, `FuelType`, `Transmission`, `Mileage`, `ImagePath`, `DailyRate`, `Status`, `CreatedAt`
3. **`Rentals`:** `Id`, `CustomerId (FK)`, `VehicleId (FK)`, `StartDate`, `EndDate`, `RentalDays`, `DailyRateSnapshot`, `TotalPrice`, `LateFee`, `Status`, `ApprovedByStaffId (FK)`, `RejectionReason`, `CreatedAt`, `UpdatedAt`
4. **`RentalHandovers`:** `Id`, `RentalId (FK)`, `StaffId (FK)`, `HandoverType (Pickup/Return)`, `HandoverDate`, `Mileage`, `HasDamage`, `DamageNotes`

---

## 6. 2 Kişilik %50 / %50 Dengeli Görev Dağılımı (Dikey Dilim)

İki üye de kendi modüllerinin **Backend Servisi + ViewModel + Avalonia XAML Arayüzü + Rapor + Video Sunum** kısımlarını uçtan uca üstlenir:

| Alan | Üye 1 (Enes) — ~%50 | Üye 2 (Ekip Arkadaşı) — ~%50 |
| :--- | :--- | :--- |
| **Faz 0 (Ortak)** | Solution, paketler, 4 Entity, `AppDbContext`, servis arayüzleri, `MainWindow` | *(Ortak kurulum)* |
| **Altyapı & Tema** | Ortak Fluent Tema (`AppStyles.axaml`), durum rozeti `Converter`'ları, `ImageStorageService`, 8–10 örnek araç fotoğrafı | `DbInitializer` (tüm roller, araçlar, her durumda kiralama + 1 gecikmiş kiralama içeren zengin seed verisi) |
| **Backend Servisleri** | `ValidationHelper`, `AuthService`, `SessionService`, `VehicleService` (CRUD, 6'lı filtre, bakım/pasif) | `RentalService` (durum makinesi, çakışma, onayda yeniden kontrol, snapshot, km/hasar, gecikme & `LateFee`), `UserManagementService`, `ReportService` |
| **Ekranlar (XAML + VM)** | 1. Giriş & Kayıt<br>2. Müşteri — Araç Listesi & Filtreler<br>3. Müşteri — Araç Detay, Ücret & Talep<br>4. Müşteri — Kiralama Takip, Geçmiş & İptal<br>5. Yönetici — Araç Filosu Yönetimi | 1. Personel — Kiralama Talep Listesi & Onay/Red<br>2. Personel — Araç Teslim & İade (Km/Hasar/Gecikme)<br>3. Personel — Günlük İşlem Özeti (4 liste)<br>4. Yönetici — Kullanıcı Yönetimi<br>5. Yönetici — Raporlar & Analizler (KPI + LiveCharts2 + DataGrid) |
| **Rapor Bölümleri** | Kapak, İçindekiler, 1. Giriş, 2. Roller, 4. Veri Doğrulama, 8. Nielsen (3 ilke), 9. Diğer Sayfalar + Word şablon birleştirme | 3. Veritabanı & MVVM/Binding/Command örnekleri, 5. Hata Yönetimi, 6. Durum Takibi, 7. Raporlar & Analizler, 8. Nielsen (3 ilke) |
| **Video Sunum (~8–9 dk / kişi)** | Ad-soyad tanıtımı, tema/tasarım, Giriş/Kayıt & doğrulamalar, Müşteri akışı, Araç Filosu yönetimi | Ad-soyad tanıtımı, DB & MVVM özeti, Personel talep/çakışma/teslim-iade/gecikme, Günlük Özet, Kullanıcı & Raporlar |

---

## 7. Planlanan Klasör Yapısı

```text
AracKiralamaYonetimSistemi/
├── Assets/Vehicles/          # Örnek araç fotoğrafları (uygulama çıktısına kopyalanır)
├── Converters/               # Durum rozeti renk/metin dönüştürücüleri
├── Data/                     # AppDbContext, DbInitializer (Seed Data)
├── Models/                   # User, Vehicle, Rental, RentalHandover, Enum'lar
├── Services/
│   ├── Interfaces/           # IAuthService, IVehicleService, IRentalService, ...
│   └── ...                   # Servis implementasyonları
├── Styles/                   # AppStyles.axaml (Ortak Fluent tema ve kart stilleri)
├── Validators/               # ValidationHelper (birebir hata mesajları)
├── ViewModels/               # MainWindowViewModel + rol bazlı ekran ViewModel'leri
└── Views/                    # MainWindow.axaml + rol bazlı Avalonia XAML görünümleri
```

---

## 8. Git Çalışma Süreci ve Ekip Kuralları

### Ekip Arkadaşı İçin İlk Kurulum
```bash
git clone https://github.com/AgileFaith07/arac-kiralama-yonetim-sistemi.git
cd arac-kiralama-yonetim-sistemi
git checkout dev
```

### Günlük Geliştirme Akışı
1. Her zaman çalışmaya başlamadan önce güncel kodu çekin:
   ```bash
   git checkout dev
   git pull origin dev
   ```
2. Kendi dalınızda çalışın (ör. `feature/enes-auth-filo` veya `feature/personel-rapor`):
   ```bash
   git checkout -b feature/modül-adi
   ```
3. Anlamlı ve küçük commit'ler atın:
   ```bash
   git add .
   git commit -m "feat: müşteri 6 kriterli araç filtreleme eklendi"
   git push -u origin feature/modül-adi
   ```
4. Modül hazır olduğunda GitHub üzerinden `dev` dalına **Pull Request** açıp birleştirin.
5. `main` dalı yalnızca test edilmiş, çalışan sürümler için kullanılır.

> **Altın Kural:** `YAPILACAKLAR.md` üzerindeki tik güncellemelerini çakışmayı önlemek için yalnızca `dev` üzerinde (merge sonrası) yapın; yerel `.db` dosyalarını kesinlikle commit'lemeyin.

---

## 9. Çalıştırma Talimatları *(Faz 0 Sonrası)*

```bash
dotnet restore
dotnet build
dotnet run --project src/AracKiralamaYonetimSistemi
```

---

## 10. Rapor, Video Sunum ve Teslimat Kuralları (Grup 5)

- **Rapor Formatı:** Times New Roman, 12 punto, 1.5 satır aralığı, sağ alt köşe sayfa numarası, İçindekiler sayfası, numaralı `Şekil X.` ve `Tablo X.` alt yazıları, resmi akademik dil, en az 5 Nielsen kullanılabilirlik ilkesi (hedef: 6 ilke).
- **Video Sunum:** En fazla **20 dakika** (hedef: 15–18 dk), **8 değerlendirme kriterinin tamamı** canlı gösterilecek, **her iki üye eşit süre** ve **kendi sesiyle** anlatacak, konuşmaya başlamadan önce **her iki üye adını soyadını söyleyecek**.
- **2 Ayrı Yükleme (Yalnızca Tek Grup Üyesi Yükler):**
  1. **1. Yükleme Alanı (Rapor + Video):** `grup5_1.zip` *(veya `grup5_1.rar`)*
  2. **2. Yükleme Alanı (Kaynak Kodlar — `bin/` ve `obj/` temiz):** `grup5_2.zip` *(veya `grup5_2.rar`)*
