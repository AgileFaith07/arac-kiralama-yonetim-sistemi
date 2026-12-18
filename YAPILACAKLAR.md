# ✅ Yapılacaklar ve İlerleme Panosu — Grup 5

**Proje:** Araç Kiralama Yönetim Sistemi (KLÜ Görsel Programlama · Güz 2026)  
**Ekip:** 🟦 **Enes Karaküp** (Üye 1) & 🟩 **Harun Berke Öztürk** (Üye 2) · **Son Teslim:** 20 Aralık 2026, 23:59  
**Proje Özeti ve Kurallar:** 👉 [README.md](./README.md)

> [!TIP]
> - **Takip Kuralı:** Bir görevi tamamladığınızda `[ ]` kutusunu `[x]` yapın. Tüm işler `feature/...` dallarında geliştirilip Pull Request ile `main` dalına birleştirilir.
> - **Kodlama ve Yorum Standardı:** Oluşturulan her sınıf, arayüz ve kritik iş kuralı metodunun üstüne `/// <summary>` ile 1–2 cümlelik kısa Türkçe görev özeti eklenir. `Id` veya `Brand` gibi amacı zaten açık olan satırlar için gereksiz yorum eklenmez.

---

## 📊 Faz Durum Özeti

| Faz | Kapsam | Sorumlu | Hedef Tarih | Durum |
| :--- | :--- | :--- | :--- | :--- |
| **Faz 0** | İdari Kayıt, Repo ve Ortak Mimari İskelet | 👥 Birlikte | 17 Aralık | 🟢 Tamamlandı |
| **Faz 1** | İlk Dikey Dilimler (Auth/Filo & Durum Motoru/Personel) | 🟦 Enes Karaküp · 🟩 Harun Berke Öztürk | 17–18 Aralık | 🟢 Tamamlandı |
| **Faz 2** | İkinci Dikey Dilimler (Müşteri & Özet/Kullanıcı/Rapor) | 🟦 Enes Karaküp · 🟩 Harun Berke Öztürk | 18–19 Aralık | 🟢 Tamamlandı |
| **Faz 3** | Entegrasyon, 8 Kabul Testi, Arayüz Yenileme ve Nielsen UX | 👥 Birlikte | 18–19 Aralık | 🟢 Tamamlandı |

- [x] Teams `Görsel_Programlama_Proje_Grupları` Excel kaydı yapıldı (**Grup 5**)
- [x] GitHub üzerinde **Private** depo açıldı ve `main` ana dalı yapılandırıldı
- [x] `.gitignore`, `README.md` ve `YAPILACAKLAR.md` hazırlandı
- [x] Harun GitHub Collaborator olarak eklendi ve daveti kabul etti
- [x] `.NET 8` + `Avalonia UI 11` MVVM solution oluşturuldu (`src/AracKiralamaYonetimSistemi`)
- [x] NuGet paketleri kuruldu (`Avalonia.Desktop`, `Fluent`, `DataGrid`, `CommunityToolkit.Mvvm`, `EF Core SQLite`)
- [x] `LiveChartsCore.SkiaSharpView.Avalonia` paketi eklendi ve derleme testi geçti
- [x] 4 tablo modeli (`User`, `Vehicle`, `Rental`, `RentalHandover`) ve Enum'lar tanımlandı
- [x] `AppDbContext` kuruldu (göreceli SQLite yolu, Unique plaka/e-posta ve FK ilişkileri)
- [x] 5 ortak servis arayüzü (`IAuthService`, `IVehicleService`, `IRentalService`, `IUserManagementService`, `IReportService`) tanımlandı
- [x] `MainWindow` rol bazlı sol menü, bildirim banner'ı ve onay diyaloğu iskeleti oluşturuldu

---

## Faz 1 · İlk Dikey Dilimler *(Paralel %50 / %50)*

### 🟦 Enes Karaküp (Tema · Kimlik Doğrulama · Araç Filosu)
- [x] Ortak Fluent tema, renk paleti ve durum rozeti dönüştürücüleri (`Styles/AppStyles.axaml`, `Converters/`)
- [x] 8–10 adet örnek araç fotoğrafının `Assets/Vehicles/` klasörüne eklenmesi (21 araç eklendi)
- [x] `ValidationHelper` yazıldı (zorunlu alan, e-posta, parola güçlülüğü, plaka/ücret — birebir hata mesajları)
- [x] `AuthService` (PBKDF2 şifre hashleme, giriş/kayıt) ve `SessionService` tamamlandı
- [x] **Ekran 1:** Giriş ve Kayıt ekranları (XAML + ViewModel)
- [x] `ImageStorageService` yazıldı (fotoğrafı yerel `Data/Images/` klasörüne kopyalama)
- [x] `VehicleService` tamamlandı (CRUD, benzersiz plaka, pozitif ücret, bakım/pasifleştirme kuralları)
- [x] **Ekran 2:** Yönetici — Araç Filosu Yönetimi (10 alanlı form + fotoğraf seçici + bakım/pasif)

### 🟩 Harun Berke Öztürk (Seed Data · Kiralama Motoru · Personel Operasyonları)
- [x] `DbInitializer` yazıldı (1 Yönetici, 1 Personel, 2 Müşteri, 8–10 araç, tüm durumlarda kiralamalar + 1 gecikmiş kiralama) (Enes Karaküp tarafından yapıldı)
- [x] `RentalService` — Tarih doğrulamaları ve `[Start, End)` çakışma kontrolü (gecikmiş aktif kiralama koruması dahil)
- [x] `RentalService` — Onay anında müsaitliğin yeniden kontrolü ve `DailyRateSnapshot` ücret + `LateFee` hesabı
- [x] `RentalService` — Durum makinesi (geçersiz geçiş engeli + gecikmiş aracın yeniden teslim engeli)
- [x] `RentalService` — Teslim/İade `RentalHandover` kaydı (`İade Km >= Teslim Km` + araç km güncelleme)
- [x] **Ekran 1:** Personel — Kiralama Talep Listesi (müşteri bilgileri, durum filtresi, Onayla/Reddet)
- [x] **Ekran 2:** Personel — Araç Teslim & İade ekranı (km, hasar, kırmızı gecikme ücreti uyarı kartı)

---

## Faz 2 · İkinci Dikey Dilimler *(Paralel %50 / %50)*

### 🟦 Enes Karaküp (Müşteri Deneyimi)
- [x] **Ekran 3:** Müşteri — Araç Listesi (Marka, Model, Kategori, Yakıt, Vites, Günlük Ücret filtresi + hızlı arama + temizle)
- [x] **Ekran 4:** Müşteri — Araç Detay & Kiralama Talebi (fotoğraf, özellikler, canlı gün/ücret hesabı, talep oluşturma)
- [x] **Ekran 5:** Müşteri — Kiralama Takip & Geçmiş (durum rozetleri, gecikme uyarısı, sadece *Beklemede* iptal)

### 🟩 Harun Berke Öztürk (Günlük Özet · Kullanıcılar · Raporlar)
- [x] **Ekran 3:** Personel — Günlük İşlem Özeti (bugün teslim edilen, iade edilen, teslimi beklenen, iadesi geciken)
- [x] `UserManagementService` (personel ekle/kaldır, müşteri listeleme, rol atama, kendi rolünü kaldırma koruması)
- [x] **Ekran 4:** Yönetici — Kullanıcı Yönetimi ekranı
- [x] `ReportService` (günlük/haftalık/aylık sayılar, tamamlanan gelir, gecikme geliri, en çok kiralanan araç/kategori, gecikmiş iadeler)
- [x] **Ekran 5:** Yönetici — Raporlar Dashboard (4 KPI kartı + LiveCharts2 grafikler + DataGrid tabloları)

---

## Faz 3 · Entegrasyon ve 8 Zorunlu Kabul Testi *(👥 Birlikte)*

- [x] Tüm dallar `main` üzerinde birleştirildi ve sıfır hatayla derleniyor
- [x] **Test 1 — Çoklu Rol:** Müşteri, Personel ve Yönetici yalnızca kendi yetki ekranlarını görüyor
- [x] **Test 2 — Kayıt Doğrulama:** Boş alanda `"Ad-soyad alanı boş bırakılamaz."`, zayıf parolada birebir parola hatası çıkıyor
- [x] **Test 3 — Çakışma & Yeniden Kontrol:** Aynı tarihe 2 talep açıldı → ilki onaylandı → ikincisinde `"Bu araç seçilen tarih aralığında müsait değildir."` çıktı
- [x] **Test 4 — Bakım / Pasif:** Bakımda veya pasif araç kiralanamıyor ve onaylanamıyor
- [x] **Test 5 — Fiyat Koruması:** Aracın günlük ücreti değişince mevcut/geçmiş kiralamanın toplam tutarı değişmiyor
- [x] **Test 6 — Teslim/İade Km:** İade km < teslim km engelleniyor; iade sonrası aracın güncel kilometresi güncelleniyor
- [x] **Test 7 — Gecikme & Geçersiz Geçiş:** Süresi geçen aktif kiralama *Gecikmiş* görünüyor, gecikme ücreti ayrı hesaplanıyor, araç yeniden teslim edilemiyor
- [x] **Test 8 — Taşınabilirlik:** Proje başka klasöre kopyalanıp `dotnet run` edildiğinde SQLite veritabanı ve fotoğraflar sorunsuz açılıyor
- [x] **Nielsen UX:** Nielsen'in 10 kullanılabilirlik ilkesinin tamamı (`?` Hızlı Kullanım Kılavuzu dahil) tüm ekranlarda tutarlı çalışıyor

---

## Faz 4 · Akademik Proje Raporu *(Paylaşımlı %50 / %50)*
### 🟦 Enes Karaküp
- [ ] Kapak Sayfası, İçindekiler ve ortak Word şablonunun kurulması
- [ ] Bölüm 1 (*Giriş*), Bölüm 2 (*Roller — Tablo 1*), Bölüm 4 (*Veri Doğrulama*)
- [ ] Bölüm 8 (*Nielsen İlkeleri — 3 ilke*) ve Bölüm 9 (*Diğer Sayfalar*) + ilgili ekran görüntüleri
- [ ] Harun'un bölümlerini şablonda birleştirip son format denetimi ve PDF dışa aktarımı

### 🟩 Harun Berke Öztürk
> Bölümler: [`Rapor/Harun_Berke_Ozturk_Rapor_Bolum_3-5-6-7-8.docx`](./Rapor/) — şekil/tablo numaraları bölüm bazlıdır (Şekil 3.1, Tablo 5.1 …); ekran görüntüleri `Rapor/ekran-goruntuleri/` klasöründedir.
- [x] Bölüm 3 (*Veritabanı/ER + MVVM, Kontroller, Data Binding ve Command örnekleri*)
- [x] Bölüm 5 (*Hata Yönetimi*), Bölüm 6 (*Durum Takibi*), Bölüm 7 (*Raporlar ve Analizler*)
- [x] Bölüm 8 (*Nielsen İlkeleri — 3 ilke*) + ilgili ekran görüntüleri

### 📋 Son Format Kontrolü *(👥 Birlikte)*
- [ ] Yazı tipi: **Times New Roman, 12 punto**, **1.5 satır aralığı**
- [ ] Tüm sayfalarda **sağ alt köşede sayfa numarası** ve başta güncel **İçindekiler**
- [ ] Her ekran görüntüsünde `Şekil X. ...`, her tabloda `Tablo X. ...` açıklaması mevcut
- [ ] Resmi ve akademik dil kontrol edildi

---

## Faz 5 · Video Sunum ve Final Teslimat *(👥 Birlikte)*

- [ ] 8 değerlendirme kriterini kapsayan sunum akışı Enes Karaküp ve Harun Berke Öztürk arasında eşit bölündü (hedef 15–18 dk)
- [ ] **Her iki üye** kendi bölümüne başlarken **adını soyadını söyledi** ve **kendi sesiyle** anlattı
- [ ] Video süresi **20 dakikayı geçmiyor** ve ses/görüntü netliği kontrol edildi
- [ ] Kaynak kod kopyasından `bin/`, `obj/` ve geçici `.db` temizlenip sıfırdan `dotnet run` doğrulandı
- [ ] **`grup5_1.zip`** *(veya `.rar`)* hazır: **Proje Raporu + Video Sunum**
- [ ] **`grup5_2.zip`** *(veya `.rar`)* hazır: **Kaynak Kodlar**
- [ ] **Yalnızca bir grup üyesi** tarafından her iki yükleme alanına **20 Aralık 23:59** öncesi yüklendi
