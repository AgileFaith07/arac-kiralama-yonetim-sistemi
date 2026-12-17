# Araç Kiralama Yönetim Sistemi

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet)
![Avalonia UI](https://img.shields.io/badge/Avalonia_UI-11-8B44AC?style=flat-square)
![SQLite](https://img.shields.io/badge/EF_Core-SQLite-003B57?style=flat-square&logo=sqlite)
![Architecture](https://img.shields.io/badge/Mimari-MVVM-2EA043?style=flat-square)
![Group](https://img.shields.io/badge/Ekip-Grup_5_%28Enes_%26_Harun%29-0969DA?style=flat-square)
![Deadline](https://img.shields.io/badge/Son_Teslim-20_Aral%C4%B1k_2026-D93F0B?style=flat-square)

**Kırklareli Üniversitesi — Yazılım Mühendisliği Bölümü**  
**Görsel Programlama Dersi · Güz 2026 Dönem Projesi**

> [!TIP]
> Güncel görev listesi ve faz bazlı ilerleme takibi için 👉 **[YAPILACAKLAR.md](./YAPILACAKLAR.md)** dosyasına geçin.

**Hızlı Erişim:** [Amaç](#1-projenin-amacı) · [Teknolojiler](#2-teknoloji-yığını) · [Roller](#3-kullanıcı-rolleri-ve-ekranlar) · [İş Kuralları](#4-kritik-iş-kuralları-ve-doğrulamalar) · [Veritabanı](#5-veritabanı-şeması) · [Görev Dağılımı](#6-2-kişilik-50--50-görev-dağılımı) · [Git & VS Code](#7-git-ve-vs-code-çalışma-akışı) · [Teslimat](#8-rapor-video-sunum-ve-teslimat)

---

## 1. Projenin Amacı

Araç kiralama süreçlerini tek bir masaüstü uygulamasında rol bazlı olarak yöneten sistem:

- **Müşteriler** araçları filtreleyip inceleyebilir, tarih aralığı seçerek otomatik ücret hesabıyla kiralama talebi oluşturabilir ve süreçlerini canlı takip edebilir.
- **Araç Kiralama Personeli** gelen talepleri onaylayıp reddedebilir, teslim/iade aşamalarında kilometre ve hasar kaydı tutabilir, günlük işlem özetini izleyebilir.
- **Yöneticiler** araç filosunu, kullanıcı/rol yetkilerini ve dönemsel gelir/kiralama analizlerini (tablo + grafik) yönetebilir.

---

## 2. Teknoloji Yığını

| Katman | Teknoloji | Kullanım Amacı |
| :--- | :--- | :--- |
| **Platform** | C# · .NET 8 | Zorunlu hedef çalışma zamanı (`net8.0`) |
| **Arayüz (UI)** | Avalonia UI 11 | `FluentTheme`, `DataGrid` ve modern masaüstü tasarım |
| **Mimari** | MVVM (`CommunityToolkit.Mvvm`) | Data Binding, `ObservableProperty`, `ICommand` / `RelayCommand` |
| **Veritabanı** | EF Core + SQLite | Sıfır kurulum, ilk açılışta otomatik şema ve örnek veri (seed) |
| **Grafikler** | KPI Kartları + LiveCharts2 + DataGrid | Etkileşimli dönemlik kiralama/gelir grafikleri *(yedek: saf XAML)* |
| **Güvenlik** | PBKDF2 + RBAC | Güvenli parola hashleme ve rol bazlı ekran/servis yetkilendirmesi |

---

## 3. Kullanıcı Rolleri ve Ekranlar

| Rol | Erişebileceği Ekranlar ve Temel İşlevler |
| :--- | :--- |
| **Ortak** | **Giriş & Kayıt:** E-posta + şifre ile giriş; Ad-Soyad, E-posta, Şifre, Telefon ile müşteri kaydı |
| **Müşteri** | **Araç Listesi:** 6'lı filtre (Marka, Model, Kategori, Yakıt, Vites, Günlük Ücret) + hızlı arama<br>**Araç Detay & Talep:** Fotoğraf, özellikler, müsaitlik, tarih seçimi ve otomatik ücret hesabı<br>**Kiralama Takip & Geçmiş:** Süreç rozetleri ve yalnızca *Beklemede* talepleri iptal etme |
| **Personel** | **Talep Yönetimi:** Müşteri bilgileriyle listeleme, onaylama ve reddetme<br>**Teslim & İade:** Gerçek tarih, kilometre, hasar kaydı ve gecikme uyarısı<br>**Günlük Özet:** Bugün teslim edilenler, iade edilenler, teslimi beklenenler, iadesi gecikenler |
| **Yönetici** | **Araç Filosu:** 10 alanla ekleme, düzenleme, silme/pasifleştirme, bakım durumu<br>**Kullanıcı Yönetimi:** Personel ekleme/kaldırma, müşteri listesi, rol atama<br>**Raporlar & Analizler:** Günlük/haftalık/aylık sayılar, tamamlanan gelir, gecikme geliri, en çok kiralanan araç/kategoriler ve gecikmiş iadeler |

---

## 4. Kritik İş Kuralları ve Doğrulamalar

### Zorunlu Doğrulama ve Hata Mesajları

> [!IMPORTANT]
> Aşağıdaki tırnak içindeki hata mesajları yönergede **birebir** verildiği için uygulamada aynen kullanılacaktır.

| Kontrol Alanı | Kural | Ekranda Gösterilecek Mesaj |
| :--- | :--- | :--- |
| **Zorunlu Alanlar** | Ad-soyad, e-posta, şifre ve telefon boş olamaz; e-posta geçerli formatta ve benzersiz olmalı | **"Ad-soyad alanı boş bırakılamaz."** *(diğer alanlar için benzer net uyarılar)* |
| **Parola Güçlülüğü** | En az 8 karakter, 1 büyük harf, 1 küçük harf ve 1 rakam içermeli | **"Parola en az 8 karakter olmalı ve bir büyük harf, bir küçük harf ile bir sayı içermelidir."** |
| **Müsaitlik & Çakışma** | Bakımda/pasif araç kiralanamaz; onaylı/aktif kiralamalarla tarih çakışması engellenir *(onay anında yeniden kontrol edilir)* | **"Bu araç seçilen tarih aralığında müsait değildir."** |
| **Tarih Geçerliliği** | Başlangıç tarihi geçmişte olamaz; bitiş tarihi başlangıca eşit veya önce olamaz | Geçersiz tarih seçimi engellenir ve alan altında uyarılır |
| **Araç & Kilometre** | Plaka benzersiz, günlük ücret pozitif (`> 0`), iade kilometresi teslim kilometresinden düşük olamaz | İlgili alan altında açıklayıcı hata mesajı gösterilir |

### Hesaplama Kuralları

| Hesap | Formül ve Not |
| :--- | :--- |
| **Kiralama Süresi** | **Bitiş Tarihi − Başlangıç Tarihi** *(bitiş günü hariç)* |
| **Toplam Ücret** | **Gün Sayısı × Rezervasyon Anındaki Günlük Ücret** *(sonraki fiyat güncellemeleri eski kayıtları etkilemez)* |
| **Gecikme Ücreti** | **Geciken Gün × Rezervasyon Günlük Ücreti** *(ana gelirden ayrı olarak raporlanır)* |
| **Tarih Çakışması** | Yarı açık aralık `[Başlangıç, Bitiş)` → `yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis` |

### Kiralama Durum Yaşam Döngüsü

```mermaid
stateDiagram-v2
    [*] --> Beklemede : Müşteri talep oluşturur
    Beklemede --> Onaylandi : Personel onaylar (Müsaitlik yeniden kontrol)
    Beklemede --> Reddedildi : Personel reddeder
    Beklemede --> IptalEdildi : Müşteri iptal eder
    Onaylandi --> Kiralandi : Personel teslim eder (Tarih, Km, Hasar)
    Kiralandi --> IadeEdildi : Personel iade alır (Tarih, Km >= TeslimKm, Hasar)
    Reddedildi --> [*]
    IptalEdildi --> [*]
    IadeEdildi --> [*]
```

> [!NOTE]
> Geçersiz tüm durum geçişleri engellenir. Planlanan bitiş tarihini aşan aktif kiralamalar **Gecikmiş** etiketiyle vurgulanır ve bu araçlar iade alınmadan yeniden teslim edilemez.

---

## 5. Veritabanı Şeması

Uygulama yerel **SQLite** kullanır. Veritabanı dosyası sabit bir yol yerine uygulamanın çalışma dizininde (`Data/arac_kiralama.db`) otomatik oluşturulur ve ilk açılışta örnek verilerle doldurulur.

```mermaid
erDiagram
    USERS ||--o{ RENTALS : "müşteri"
    USERS ||--o{ RENTAL_HANDOVERS : "personel"
    VEHICLES ||--o{ RENTALS : "kiralanan araç"
    RENTALS ||--o{ RENTAL_HANDOVERS : "teslim ve iade"

    USERS {
        int Id PK
        string FullName
        string Email UK
        string PasswordHash
        string Phone
        string Role
        bool IsActive
        datetime CreatedAt
    }

    VEHICLES {
        int Id PK
        string PlateNumber UK
        string Brand
        string Model
        int Year
        string Category
        string FuelType
        string Transmission
        int Mileage
        string ImagePath
        decimal DailyRate
        string Status
    }

    RENTALS {
        int Id PK
        int CustomerId FK
        int VehicleId FK
        date StartDate
        date EndDate
        int RentalDays
        decimal DailyRateSnapshot
        decimal TotalPrice
        decimal LateFee
        string Status
        int ApprovedByStaffId FK
    }

    RENTAL_HANDOVERS {
        int Id PK
        int RentalId FK
        int StaffId FK
        string HandoverType
        datetime HandoverDate
        int Mileage
        bool HasDamage
        string DamageNotes
    }
```

<details>
<summary><strong>Tablo özetleri ve kısıt detayları için tıklayın</strong></summary>

| Tablo | Görevi | Önemli Kısıtlar |
| :--- | :--- | :--- |
| **Users** | Müşteri, Personel ve Yönetici hesapları | `Email` benzersiz (UNIQUE), parola PBKDF2 hash |
| **Vehicles** | Araç filosu ve bakım/pasif durumu | `PlateNumber` benzersiz, `DailyRate > 0`, göreceli `ImagePath` |
| **Rentals** | Kiralama talepleri, fiyat anlık görüntüsü ve süreç durumu | `DailyRateSnapshot` ile fiyat koruması, ayrı `LateFee` alanı |
| **RentalHandovers** | Teslim (`Pickup`) ve iade (`Return`) tarih/km/hasar kayıtları | İade kilometresi teslim kilometresinden düşük olamaz |

</details>

---

## 6. 2 Kişilik %50 / %50 Görev Dağılımı

İki üye de kendi modüllerini **Servis + ViewModel + Avalonia XAML + Rapor + Video Sunum** şeklinde uçtan uca geliştirir:

| Sorumluluk | 🟦 Enes (Üye 1 — ~%50) | 🟩 Harun (Üye 2 — ~%50) |
| :--- | :--- | :--- |
| **Altyapı & Tema** | Ortak Fluent Tema, renk/rozet stilleri, `ImageStorageService`, 8–10 örnek araç görseli | `DbInitializer` (tüm roller, araçlar, tüm durumlarda kiralamalar + 1 gecikmiş örnek) |
| **Backend Servisleri** | `ValidationHelper`, `AuthService`, `SessionService`, `VehicleService` | `RentalService` (durum makinesi, çakışma, gecikme & `LateFee`), `UserManagementService`, `ReportService` |
| **5 Ekran (XAML + VM)** | 1. Giriş & Kayıt<br>2. Müşteri — Araç Listesi & 6'lı Filtre<br>3. Müşteri — Araç Detay & Talep<br>4. Müşteri — Kiralama Takip & İptal<br>5. Yönetici — Araç Filosu Yönetimi | 1. Personel — Kiralama Talep Listesi & Onay/Red<br>2. Personel — Araç Teslim & İade (Km/Hasar/Gecikme)<br>3. Personel — Günlük İşlem Özeti (4 liste)<br>4. Yönetici — Kullanıcı Yönetimi<br>5. Yönetici — Raporlar Dashboard (KPI + Grafik + Tablo) |
| **Rapor Bölümleri** | Kapak, İçindekiler, Bölüm 1, 2, 4, Nielsen (3 ilke), Bölüm 9 + son Word birleştirme | Bölüm 3 (DB + MVVM/Binding/Command), Bölüm 5, 6, 7, Nielsen (3 ilke) |
| **Video Sunum (~8–9 dk)** | Ad-soyad tanıtımı, tasarım & tema, Giriş/Kayıt & doğrulamalar, Müşteri akışı, Araç Filosu | Ad-soyad tanıtımı, DB & MVVM özeti, Personel akışı & çakışma/gecikme, Günlük Özet, Kullanıcı & Raporlar |

<details>
<summary><strong>Planlanan proje klasör yapısı için tıklayın</strong></summary>

```text
Görsel Programlama Dönem Ödevi/
├── .gitignore
├── README.md
├── YAPILACAKLAR.md
├── AracKiralamaYonetimSistemi.sln
└── src/
    └── AracKiralamaYonetimSistemi/
        ├── Assets/Vehicles/      # Örnek araç fotoğrafları
        ├── Converters/           # Durum rozeti renk ve metin dönüştürücüleri
        ├── Data/                 # AppDbContext ve DbInitializer
        ├── Models/               # User, Vehicle, Rental, RentalHandover, Enum'lar
        ├── Services/
        │   ├── Interfaces/       # Ortak servis sözleşmeleri
        │   └── ...               # Servis sınıfları
        ├── Styles/               # AppStyles.axaml (Ortak Fluent tema ve kartlar)
        ├── Validators/           # ValidationHelper
        ├── ViewModels/           # MVVM ViewModel sınıfları
        └── Views/                # Avalonia .axaml ekranları
```

</details>

---

## 7. Git ve VS Code Çalışma Akışı

### Harun İçin İlk Kurulum
```bash
git clone https://github.com/AgileFaith07/arac-kiralama-yonetim-sistemi.git
cd arac-kiralama-yonetim-sistemi
```

### Günlük Akış (VS Code veya Terminal)
1. **Başlarken güncel kodu çek:** `git checkout main && git pull origin main` *(VS Code: Source Control → `⋯` → Pull)*
2. **Kendi özellik dalını aç:** `git checkout -b feature/enes-auth` veya `feature/harun-personel`
3. **Kaydet ve gönder:** `git add .` → `git commit -m "Açıklayıcı Türkçe mesaj"` → `git push -u origin <dal-adi>`
4. **Birleştir:** Modül bitip `dotnet build` hatasız geçtiğinde GitHub'da **`main`** dalına Pull Request aç ve birleştir.

### Çalıştırma
```bash
dotnet restore
dotnet build
dotnet run --project src/AracKiralamaYonetimSistemi
```

### Varsayılan Test (Demo) Hesapları
İlk açılışta `DbInitializer` tarafından aşağıdaki 4 hesap otomatik oluşturulur *(tüm parolalar parola güçlülüğü kuralına uygundur)*:

| Rol | Ad Soyad | E-posta | Parola |
| :--- | :--- | :--- | :--- |
| **Yönetici** | Sistem Yöneticisi | `admin@arackiralama.com` | `Admin123!` |
| **Personel** | Ahmet Yılmaz | `personel@arackiralama.com` | `Personel123!` |
| **Müşteri 1** | Zeynep Demir | `zeynep@arackiralama.com` | `Musteri123!` |
| **Müşteri 2** | Mehmet Kaya | `mehmet@arackiralama.com` | `Musteri123!` |

> [!WARNING]
> Çakışmayı önlemek için yerel `.db` dosyalarını kesinlikle commit'lemeyin (`.gitignore` otomatik gizler) ve `YAPILACAKLAR.md` tik güncellemelerini yalnızca kendi PR'ınızla veya doğrudan güncel `main` üzerinde yapın.

---

## 8. Rapor, Video Sunum ve Teslimat

| Teslim Öğesi | Kural ve Gereksinimler |
| :--- | :--- |
| **Proje Raporu** | Times New Roman **12 pt**, **1.5 satır aralığı**, sağ alt sayfa numarası, İçindekiler sayfası, numaralı `Şekil X.` ve `Tablo X.` alt yazıları, resmi akademik dil, **en az 5 (hedef: 6) Nielsen ilkesi** |
| **Video Sunum** | En fazla **20 dakika** *(hedef: 15–18 dk)*, 8 değerlendirme kriterinin tamamı canlı demoda, **her iki üye eşit süre ve kendi sesiyle**, konuşmaya başlamadan önce **her iki üye adını soyadını söyleyecek** |
| **Yükleme Alanı 1** | **`grup5_1.zip`** *(veya `.rar`)* → Proje Raporu + Video Sunum |
| **Yükleme Alanı 2** | **`grup5_2.zip`** *(veya `.rar`)* → Kaynak Kodlar *(`bin/` ve `obj/` klasörleri temizlenmiş)* |
| **Yükleyen Kişi** | Her iki yükleme de **grubun yalnızca bir üyesi** tarafından **20 Aralık 2026, 23:59** öncesi yapılmalıdır |
