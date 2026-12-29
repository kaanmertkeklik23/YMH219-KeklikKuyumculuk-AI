# KEKLİK KUYUMCULUK AI — Yapay Zeka Destekli Kuyumculuk Otomasyon Sistemi

> **Fırat Üniversitesi — Teknoloji Fakültesi — Yazılım Mühendisliği Bölümü**  
> **Ders:** YMH219 – Nesne Tabanlı Programlama (NTP) Dönem Sonu Projesi  
> **Geliştirici:** Kaan Mert KEKLİK (`250541053`)  
> **Proje Yürütücüleri:** Dr. Öğr. Üyesi V. Cem BAYDOĞAN • Arş. Gör. Beyzanur DURMUŞ  
> **Tarih:** Aralık 2026

---

## Proje Raporu & Belgeler (Hızlı Erişim)

- **Proje Raporu (PDF — 22 Sayfa, Tüm UML/ER Diyagramları & Ekran Görüntüleri):** [YMH219_KeklikKuyumculuk_AI_Proje_Raporu.pdf](./YMH219_KeklikKuyumculuk_AI_Proje_Raporu.pdf)
- **Proje Raporu (Düzenlenebilir Word `.docx`):** [YMH219_KeklikKuyumculuk_AI_Proje_Raporu.docx](./YMH219_KeklikKuyumculuk_AI_Proje_Raporu.docx)
- **Örnek Çıktı Belgeleri (PDF):** [Örnek Satış Faturası](./Dokumantasyon/Ornek_Satis_Faturasi.pdf) • [Örnek Gün Sonu Z-Raporu](./Dokumantasyon/Ornek_Gun_Sonu_ZRaporu.pdf)
- **Tek Tıkla İndirme (GitHub Release v1.0.0):** https://github.com/kaanmertkeklik23/YMH219-KeklikKuyumculuk-AI/releases/tag/v1.0.0

---

## Proje Hakkında

**Keklik Kuyumculuk AI**, Elazığ'da faaliyet gösteren gerçek bir kuyumculuk işletmesi (**Keklik Kuyumculuk — Zihni Keklik**) iş akışları baz alınarak **C# (.NET 10 WinForms)**, **DevExpress 26.2.3**, **SQLite** ve **Çoklu Yapay Zeka (Multi-AI)** mimarisiyle geliştirilmiş kapsamlı bir masaüstü kuyumculuk otomasyon sistemidir.

### Öne Çıkan Özellikler
- **5 Saniyelik Hibrit Canlı Altın Kuru Akışı:** Kapalıçarşı makas verileri (`truncgil`) + 7/24 global spot (`PAXGUSDT × USDTTRY`) hibrit entegrasyonu; 10 altın türü (`Has`, `Gram`, `22K Bilezik`, `18K`, `14K`, `Çeyrek`, `Yarım`, `Tam`, `Cumhuriyet`, `Reşat`) fotoğraflı vitrin kartlarında anlık güncellenir ve SQLite veritabanına işlenir. İnternet kesilirse otomatik çevrimdışı yedek moda geçer.
- **Satış & Bozdurma (POS) + Pro İşçilik Paneli:** Yüzde (`%`) / Sabit (`₺`) işçilik modu, hızlı işçilik çipleri (`%0`, `%4 Burma`, `%6 Bilezik`, `%12 18K`, `%15 14K`), **AI Akıllı Sepet** (doğal Türkçe cümleden otomatik sepet doldurma), **Anlık Kur Kâr Koruması**, **24K Has (Milyem) Hesabı** ve **MASAK** eşiği uyarısı.
- **Çift QR Kodlu Lüks Fatura & Gün Sonu Z-Raporu:** Mağaza logosu, Dijital Belge Doğrulama QR + `@keklikkuyumculuk` Instagram QR, yazıyla tutar, tek tıkla Yazdır / PDF / PNG çıktı ve opsiyonel **DevExpress XtraReport** desteği.
- **6 Sağlayıcılı Hibrit Yapay Zeka Danışmanı:** Dahili Çevrimdışı Motor (**Doğrusal Regresyon + SMA** trend tahmini, bütçe portföy optimizasyonu, takas analizi) + **Google Gemini, OpenAI, Groq, DeepSeek ve Ollama** desteği.
- **C# `delegate / event` Canlı Kur Alarmları:** Hedef fiyat üstü/altı alarmlar her canlı kur güncellemesinde değerlendirilir ve olay (event) fırlatılarak bildirim + denetim logu üretir.
- **Rol Bazlı Güvenlik (RBAC), SHA-256 Giriş, Denetim İzi & Sıcak Yedekleme:** `Yönetici`, `Mağaza Sahibi` ve `Kasiyer` rolleri, tüm kritik işlemlerin kaydedildiği `IslemLoglari` (Audit Trail) ve **SQLite Online Backup API** ile tek tıkla sıcak veritabanı yedeği.
- **Ek Kuyumculuk Araçları:** Emanet Altın & Veresiye (Has Cari), 2. Monitör **Müşteri Kur Ekranı** ve çift yönlü **Canlı Altın Çevirici**.

---

## Nesne Tabanlı Programlama (NTP / OOP) Mimarisi

| Kavram / Desen | Uygulandığı Sınıf / Dosya |
|---|---|
| **Soyutlama (Abstraction)** | `Models/AltinUrunu.cs` (`abstract class AltinUrunu`) |
| **Kapsülleme (Encapsulation)** | `AlisFiyati`, `SatisFiyati`, `StokMiktari` alanlarında negatif değer koruması ve yuvarlama |
| **Kalıtım & Polimorfizm** | `SarrafiyeAltin`, `GramVeHasAltin`, `IscilikliTakiAltin` → `SatisTutariHesapla` / `AlisTutariHesapla` `override` |
| **Factory Pattern** | `AltinUrunFabrikasi.Olustur(AltinKategorisi)` |
| **Interface & DIP** | `IVeritabaniServisi`, `IKurServisi`, `IYapayZekaServisi` |
| **Özel İstisnalar (Custom Exceptions)** | `KuyumculukIstisnasi`, `YetersizStokException`, `KurServisException`, `GecersizIslemException` |
| **Delegate & Event (Observer)** | `Services/KurAlarmServisi.cs` (`KurAlarmTetiklendiHandler`, `KurAlarmEventArgs`, `event AlarmTetiklendi`) |
| **Transaction & SQL Injection Koruması** | `Data/SqliteVeritabaniServisi.cs` (`BeginTransaction / Commit / Rollback`, parametreli sorgular) |

---

## Kullanılan DevExpress 26.2.3 Bileşenleri

- `FluentDesignForm`, `NavigationFrame`, `XtraForm`, `XtraUserControl`, `XtraTabControl`
- `GridControl` / `GridView` (fotoğraflı sütunlar, koşullu biçimlendirme, gruplama, özet satırları, Excel/PDF dışa aktarım)
- `ChartControl` (Spline Area canlı kur trend grafiği + Doughnut satış dağılım grafiği)
- `XtraReport` (`SatisFisiRaporu`, `GunSonuZRaporu`)
- `AlertControl`, `SimpleButton`, `TextEdit`, `SpinEdit`, `LookUpEdit`, `ComboBoxEdit`, `BonusSkins`

---

## Kurulum ve Çalıştırma

### Gereksinimler
- Windows 10 / 11 (x64)
- .NET 10 SDK (`net10.0-windows`)
- DevExpress WinForms & Reporting `26.2.3` (yerel NuGet paketi veya DevExpress NuGet feed)

### Derleme ve Başlatma
```powershell
git clone https://github.com/kaanmertkeklik23/YMH219-KeklikKuyumculuk-AI.git
cd YMH219-KeklikKuyumculuk-AI
dotnet restore
dotnet build
dotnet run
```

### Varsayılan Giriş Bilgileri (SHA-256)
| Kullanıcı Adı | Şifre | Rol | Yetki |
|---|---|---|---|
| `admin` | `1234` | Yönetici | Tam Yetki (Kâr, Z-Raporu, Stok/Kur, DB Yedek) |
| `zihni` | `1234` | Mağaza Sahibi | Tam Yetki |
| `kasiyer` | `1234` | Kasiyer | Tezgâh & Satış (Kâr/Z-Raporu ve manuel kur kısıtlı) |

### Otomatik Test Paketi (13 Aşamalı Self-Test)
```powershell
AureliaAI_Kuyumculuk.exe --selftest
```
SHA-256 giriş, hibrit canlı kur, müşteri, emanet altın, ardışık satış, bozdurma, `YetersizStokException`, filigransız çift QR fatura & Z-Raporu, AI motoru, Audit Log, `delegate/event` kur alarmı ve SQLite Online Backup adımlarını otomatik doğrular.
