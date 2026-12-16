# Yapılacaklar Listesi ve İlerleme Takibi — Grup 5

> **Proje:** Araç Kiralama Yönetim Sistemi (KLÜ Görsel Programlama — Güz 2026)  
> **Son Teslim:** 20 Aralık 2026, Saat 23:59  
> **Genel Mimari ve Kurallar:** [README.md](./README.md)

---

## Faz 0: İdari Hazırlık ve Ortak Mimari İskelet *(17 Aralık — Birlikte)*

- [x] Teams `Görsel_Programlama_Proje_Grupları` Excel dosyasına kayıt (**Grup 5**)
- [x] GitHub üzerinde **Private** repo oluşturuldu (`arac-kiralama-yonetim-sistemi`)
- [x] `.gitignore`, `README.md` ve `YAPILACAKLAR.md` oluşturuldu
- [ ] Ekip arkadaşı GitHub Collaborator olarak eklendi ve daveti kabul etti
- [ ] `.NET 8` + `Avalonia UI 11` MVVM solution iskeleti oluşturuldu (`src/AracKiralamaYonetimSistemi`)
- [ ] NuGet paketleri kuruldu ve derleme testi yapıldı:
  - [ ] `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Controls.DataGrid`
  - [ ] `CommunityToolkit.Mvvm`
  - [ ] `Microsoft.EntityFrameworkCore.Sqlite`
  - [ ] `LiveChartsCore.SkiaSharpView.Avalonia` *(derleme/çalışma kontrolü)*
- [ ] 4 Entity modeli (`User`, `Vehicle`, `Rental`, `RentalHandover`) ve Enum'lar oluşturuldu
- [ ] `AppDbContext` (Unique plaka/e-posta ve FK ilişkileriyle) kuruldu
- [ ] Servis arayüzleri (`IAuthService`, `IVehicleService`, `IRentalService`, `IUserManagementService`, `IReportService`) tanımlandı
- [ ] `MainWindow` rol bazlı navigasyon iskeleti, bildirim banner'ı ve onay diyaloğu hazırlandı

---

## Faz 1: İlk Dikey Dilimler *(17 Aralık Akşam – 18 Aralık Öğle — Paralel %50 / %50)*

### Üye 1 (Enes)
- [ ] Ortak Fluent tema, renk paleti ve durum rozeti dönüştürücüleri (`Styles/AppStyles.axaml`, `Converters/`)
- [ ] 8–10 adet örnek araç fotoğrafının `Assets/Vehicles/` altına eklenmesi
- [ ] `ValidationHelper` (zorunlu alan, e-posta, parola güçlülüğü, plaka/ücret — **birebir hata mesajları**)
- [ ] `AuthService` (PBKDF2 hashleme, giriş/kayıt) + `SessionService`
- [ ] **Giriş ve Kayıt Ekranları** (`LoginView/VM`, `RegisterView/VM`)
- [ ] `ImageStorageService` (fotoğrafı yerel `Data/Images/` klasörüne kopyalama + göreceli yol)
- [ ] `VehicleService` (CRUD, plaka benzersizlik, pozitif ücret, bakım/pasifleştirme kuralları)
- [ ] **Yönetici — Araç Filosu Yönetimi Ekranı** (10 alanlı form + fotoğraf seçici + bakım/pasif)

### Üye 2 (Ekip Arkadaşı)
- [ ] `DbInitializer` (otomatik DB oluşturma + zengin örnek veri: 1 Yönetici, 1 Personel, 2 Müşteri, 8–10 araç, her durumda kiralama + 1 gecikmiş kiralama)
- [ ] `RentalService` çekirdek iş kuralları:
  - [ ] Tarih doğrulamaları (`Start >= Today`, `End > Start`)
  - [ ] `[Start, End)` yarı açık tarih çakışma kontrolü (gecikmiş aktif kiralama koruması dahil)
  - [ ] `Onaylandı` geçişinde müsaitliğin yeniden kontrolü
  - [ ] Süre (bitiş günü hariç) + `DailyRateSnapshot` toplam ücret + opsiyonel `LateFee` hesabı
  - [ ] Durum makinesi (geçersiz durum geçişlerinin ve gecikmiş aracın yeniden tesliminin engellenmesi)
  - [ ] Teslim/İade `RentalHandover` kaydı (`ReturnMileage >= PickupMileage` + araç km güncellemesi)
- [ ] **Personel — Kiralama Talep Listesi Ekranı** (müşteri bilgileri, durum filtresi, Onayla/Reddet)
- [ ] **Personel — Araç Teslim & İade Ekranı** (teslim/iade tarih, km, hasar kaydı, kırmızı gecikme ücreti uyarı kartı)

---

## Faz 2: İkinci Dikey Dilimler *(18 Aralık Öğleden Sonra – 19 Aralık Öğle — Paralel %50 / %50)*

### Üye 1 (Enes)
- [ ] **Müşteri — Araç Listesi Ekranı** (6'lı filtre: Marka, Model, Kategori, Yakıt, Vites, Günlük Ücret + hızlı arama + filtre temizleme)
- [ ] **Müşteri — Araç Detay & Kiralama Talebi Ekranı** (fotoğraf, tüm özellikler, müsaitlik, canlı gün & ücret önizlemesi, talep oluşturma)
- [ ] **Müşteri — Kiralama Takip & Geçmiş Ekranı** (durum rozetleri, gecikme uyarısı, yalnızca `Beklemede` talebi iptal etme)

### Üye 2 (Ekip Arkadaşı)
- [ ] **Personel — Günlük İşlem Özeti Ekranı** (bugün teslim edilenler, bugün iade edilenler, teslimi beklenenler, iadesi gecikenler)
- [ ] `UserManagementService` (personel ekle/kaldır, müşteri listeleme, rol atama, kendi yetkisini kaldırma koruması)
- [ ] **Yönetici — Kullanıcı Yönetimi Ekranı**
- [ ] `ReportService` (günlük/haftalık/aylık filtre, kiralama sayıları, tamamlanan toplam gelir + ayrı gecikme geliri, en çok kiralanan araçlar, en çok kiralanan kategoriler, gecikmiş iadeler)
- [ ] **Yönetici — Raporlar & Analizler Ekranı** (4 KPI kartı + LiveCharts2 grafikler + DataGrid tabloları)

---

## Faz 3: Entegrasyon, 8 Kabul Testi ve UX Kontrolü *(19 Aralık Öğleden Sonra — Birlikte)*

- [ ] Tüm dallar `dev` üzerinde birleştirildi ve hatasız derleniyor
- [ ] **Test 1 — Çoklu Rol Güvenliği:** Müşteri, Personel ve Yönetici yalnızca kendi ekranlarına erişebiliyor
- [ ] **Test 2 — Kayıt Doğrulamaları:** Boş alanda `"Ad-soyad alanı boş bırakılamaz."`, zayıf parolada birebir parola hatası çıkıyor
- [ ] **Test 3 — İki Aşamalı Çakışma:** İki müşteri aynı tarihe talep açtı → ilki onaylandı → ikincisinde `"Bu araç seçilen tarih aralığında müsait değildir."` uyarısı çıktı
- [ ] **Test 4 — Bakım / Pasif Koruması:** Bakımda veya pasif araç kiralanamıyor / onaylanamıyor
- [ ] **Test 5 — Fiyat Koruması:** Aracın günlük ücreti güncellenince mevcut/geçmiş kiralamanın toplam ücreti değişmiyor
- [ ] **Test 6 — Teslim/İade Kilometre & Hasar:** `İade Km < Teslim Km` engelleniyor; iade sonrası aracın güncel km'si güncelleniyor
- [ ] **Test 7 — Gecikme & Geçersiz Geçişler:** Planlanan bitişi geçen aktif kiralama "Gecikmiş" görünüyor, gecikme ücreti ayrı hesaplanıyor, gecikmiş araç yeniden teslim edilemiyor, geçersiz durum geçişleri engelli
- [ ] **Test 8 — Taşınabilirlik Testi:** Proje başka klasöre kopyalanıp sıfırdan `dotnet run` edildiğinde SQLite veritabanı ve tüm araç fotoğrafları hatasız açılıyor
- [ ] **Nielsen İlkeleri Kontrolü:** En az 5 (hedef: 6) kullanılabilirlik ilkesi tüm ekranlarda tutarlı çalışıyor

---

## Faz 4: Akademik Proje Raporu *(19 Aralık Akşam – 20 Aralık Sabah — %50 / %50)*

### İçerik Yazımı
- [ ] **Üye 1:** Kapak Sayfası, İçindekiler, `1. Giriş`, `2. Kullanıcı Rollerine Göre İşlevler` (`Tablo 1`), `4. Veri Doğrulama`, `8. Nielsen İlkeleri (3 ilke)`, `9. Diğer Sayfalar` + ilgili ekran görüntüleri
- [ ] **Üye 2:** `3. Veritabanı ile İlgili Bilgiler` (ER/tablolar + **MVVM, kontroller, Data Binding ve Command örnekleri**), `5. Hata Yönetimi`, `6. Durum Takibi`, `7. Raporlar ve Analizler`, `8. Nielsen İlkeleri (3 ilke)` + ilgili ekran görüntüleri

### Format Denetimi *(Birleştirme Sonrası)*
- [ ] Yazı tipi: **Times New Roman, 12 punto**, **1.5 satır aralığı**
- [ ] Tüm sayfalarda **sağ alt köşede sayfa numarası**
- [ ] Başlangıçta güncel **İçindekiler** sayfası (başlıklar hiyerarşik numaralı)
- [ ] Her ekran görüntüsünün altında `Şekil X. ...`, her tablonun `Tablo X. ...` açıklaması var
- [ ] Resmi ve akademik dil kontrol edildi; PDF olarak dışa aktarıldı

---

## Faz 5: Video Sunum ve Final Teslimat *(20 Aralık Öğleden Sonra – Akşam — Birlikte)*

- [ ] Sunum akışı 8 değerlendirme kriterinin tamamını kapsayacak şekilde 2 kişiye eşit bölündü (hedef 15–18 dk, **maks. 20 dk**)
- [ ] **Her iki ekip üyesi** kendi bölümüne başlarken **adını soyadını söyledi** ve **kendi sesiyle** anlattı
- [ ] Video süresi **20 dakikayı geçmiyor** ve ses/görüntü netliği kontrol edildi
- [ ] Kaynak kod kopyasından `bin/`, `obj/` ve yerel geçici `.db` temizlenip sıfırdan `dotnet build` / `dotnet run` doğrulandı
- [ ] **`grup5_1.zip`** (veya `.rar`) hazırlandı: **Proje Raporu + Video Sunum**
- [ ] **`grup5_2.zip`** (veya `.rar`) hazırlandı: **Kaynak Kodlar**
- [ ] **Yalnızca bir grup üyesi** tarafından her iki yükleme alanına 20 Aralık 23:59'dan önce yüklendi
