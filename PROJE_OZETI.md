# KEKLİK KUYUMCULUK — Zihni Keklik | AI Destekli Kuyumculuk Otomasyonu

**Ders:** YMH219 — Nesne Tabanlı Programlama (Dönem Sonu Projesi)  
**Teknolojiler:** C# .NET 10 WinForms • DevExpress 26.2.3 • SQLite (`Microsoft.Data.Sqlite`) • Canlı Piyasa API • Çoklu Yapay Zeka

---

## Tamamlanan Modüller (V3 — 29 Aralık 2026)

1. **Canlı Vitrin Panosu (`Controls/DashboardControl.cs`)**
   - 5×2 DPI-uyarlı, sıfır taşmalı fotoğraflı altın vitrin kartları (`AltinVitrinKarti`)
   - Canlı `Trunçgil v4` / Kapalıçarşı kur akışı (5 sn / 10 sn / 30 sn / Manuel) + USD, EUR, Gümüş üst şeridi
   - 4 KPI kartı (Günlük Ciro, Tahmini Günlük Kâr, Kasa Toplam Değeri + **Net Has Altın gr**, Kritik Stok)
   - DevExpress `ChartControl` (`SplineArea` fiyat trendi + `Doughnut` satış dağılımı)

2. **Hızlı Satış / Bozdurma POS (`Controls/SatisPosControl.cs`)**
   - 5×2 fotoğraflı hızlı altın seçici + `SATIŞ / BOZDURMA` modu
   - **AI Akıllı Sepet** (doğal Türkçe komutla sepete otomatik ürün ekleme)
   - **Canlı Kâr Koruma (Profit Guard)**: Sepette ürün beklerken kur değişirse anlık TL fark uyarısı ve tek tık kur güncelleme
   - **MASAK Eşik Uyarısı** (`≥ 185.000 ₺`) ve anlık **Net Has Karşılığı + Net İşlem Kârı**

3. **Lüks Mücevherat Faturası & Sertifika (`Reports/SatisFisiRaporu.cs`)**
   - DevExpress `XtraReport` + gerçek **KEKLİK KUYUMCULUK — Zihni Keklik** logosu
   - Gerçek mağaza adresi (`İzzetpaşa Mah. Hürriyet Cad. İzzetpaşa Camii Pasajı No: 82/A, Elazığ`) ve telefon (`0532 516 44 23`)
   - **Çift QR Kod:** Dijital Belge Doğrulama + doğrudan `@keklikkuyumculuk` Instagram sayfasını açan QR kod
   - 8 sütunlu kalem tablosu (`Has gr` dahil) + otomatik **Türkçe Yazıyla Tutar** + PDF dışa aktarım

4. **Çoklu Yapay Zeka Danışmanı (`Services/HibritYapayZekaServisi.cs`, `Controls/YapayZekaControl.cs`)**
   - 6 sağlayıcı desteği: Keklik Yerleşik AI, Google Gemini, OpenAI GPT, Groq, DeepSeek, Yerel Ollama
   - Lineer Regresyon + 5-Periyot SMA teknik trend tahmini, bütçe sepet optimizasyonu, bozdurma/takas fark hesabı ve stok tedarik analizi

5. **Fotoğraflı Stok & Has Kasa (`Controls/StokKurControl.cs`) & Fiş Arşivi / Müşteriler (`Controls/GecmisMusteriControl.cs`)**
   - DevExpress `GridControl` (`RepositoryItemPictureEdit` fotoğraflı satırlar, gruplama, arama, alt toplam, kritik stok kırmızı uyarısı, Excel & PDF aktarım)

6. **Müşteri Canlı Kur Vitrini (`Forms/MusteriKurEkraniForm.cs`)**
   - Mağaza içi ikinci ekran / TV vitrini için ayrı pencerede canlı senkronize müşteri ekranı

7. **NTP (OOP) Mimarisi**
   - Soyut `AltinUrunu` → `SarrafiyeAltin`, `GramVeHasAltin`, `IscilikliTakiAltin` (Kalıtım, Kapsülleme, Polimorfizm)
   - `AltinUrunFabrikasi` (Factory Pattern), `IVeritabaniServisi` / `IKurServisi` / `IYapayZekaServisi` (Dependency Inversion), özel istisnalar (`YetersizStokException`, `KurServisException`, `GecersizIslemException`)

---

## Yarın Yapılabilecek Ekstra Parlatmalar (İsteğe Bağlı)
- Açılışta şifreli/rollü **Giriş (Login) Ekranı** (Yönetici / Kasiyer)
- Gerçek **Gemini / Groq API anahtarı** bağlantısı testi
- Yeni altın ürünü ekleme modalı & emanet/veresiye takibi
- Hocaya teslim edilecek **Proje Teslim Raporu (DOCX / PDF)** ve kısa sunum akışı
