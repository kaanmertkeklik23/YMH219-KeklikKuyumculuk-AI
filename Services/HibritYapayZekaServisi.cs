using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;

namespace AureliaAI_Kuyumculuk.Services
{
    /// <summary>
    /// Hibrit Yapay Zeka Motoru:
    /// 1) Gemini / OpenAI / Groq / Yerel Ollama LLM API'lerine veritabanı bağlamıyla (RAG) sorgu atar.
    /// 2) İnternet veya API anahtarı yoksa yerleşik İstatistiksel Trend (Lineer Regresyon + SMA),
    ///    Bütçe Portföy Optimizasyonu, Doğal Dil Sepet Ayrıştırıcı ve Kuyumcu Danışman Motoru ile kesintisiz yanıt üretir.
    /// </summary>
    public sealed class HibritYapayZekaServisi : IYapayZekaServisi
    {
        private readonly IVeritabaniServisi _db;
        private readonly HttpClient _httpClient;

        public HibritYapayZekaServisi(IVeritabaniServisi db)
        {
            _db = db;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        }

        /// <summary>
        /// Kur geçmişi üzerinde En Küçük Kareler Lineer Regresyonu + Hareketli Ortalama (SMA) uygular.
        /// </summary>
        public TrendAnalizSonucu TrendAnaliziYap(string altinKodu)
        {
            var urun = _db.AltinUrunuGetirKodla(altinKodu);
            var gecmis = _db.KurGecmisiniGetir(altinKodu, 24);

            if (urun == null)
            {
                return new TrendAnalizSonucu { AltinKodu = altinKodu, AltinAdi = altinKodu, Sinyal = "VERİ YOK" };
            }

            if (gecmis.Count < 3)
            {
                return new TrendAnalizSonucu
                {
                    AltinKodu = urun.Kod,
                    AltinAdi = urun.Ad,
                    GuncelFiyat = urun.SatisFiyati,
                    HareketliOrtalama = urun.SatisFiyati,
                    TahminiSonrakiFiyat = urun.SatisFiyati,
                    Sinyal = "YATAY",
                    GuvenYuzdesi = 60,
                    OzetYorum = "Yeterli kur geçmişi biriktiğinde otomatik trend tahmini derinleşecektir."
                };
            }

            int n = gecmis.Count;
            double[] y = gecmis.Select(g => (double)g.SatisFiyati).ToArray();
            double sma = y.Skip(Math.Max(0, n - 5)).Average();

            // Basit Lineer Regresyon: y = a + b*x
            double sumX = 0, sumY = 0, sumXY = 0, sumXX = 0;
            for (int i = 0; i < n; i++)
            {
                sumX += i;
                sumY += y[i];
                sumXY += i * y[i];
                sumXX += i * i;
            }

            double denom = (n * sumXX) - (sumX * sumX);
            double egim = denom != 0 ? ((n * sumXY) - (sumX * sumY)) / denom : 0;
            double kesim = (sumY - (egim * sumX)) / n;

            double tahmin = kesim + egim * n;
            double ilk = y[0];
            double son = y[n - 1];
            decimal degisimYuzde = ilk > 0 ? Math.Round((decimal)(((son - ilk) / ilk) * 100.0), 2) : 0m;

            // R-kare (güven skoru için)
            double yOrt = sumY / n;
            double ssTot = y.Sum(v => Math.Pow(v - yOrt, 2));
            double ssRes = 0;
            for (int i = 0; i < n; i++)
            {
                double pred = kesim + egim * i;
                ssRes += Math.Pow(y[i] - pred, 2);
            }
            double r2 = ssTot > 0 ? Math.Max(0, 1.0 - (ssRes / ssTot)) : 0.5;
            int guven = Math.Clamp((int)Math.Round(55 + r2 * 40), 55, 96);

            string sinyal;
            string yorum;
            if (degisimYuzde >= 0.45m && son >= sma)
            {
                sinyal = "YÜKSELİŞ TRENDİ";
                yorum = $"{urun.Ad} son {n} kayıtta %{degisimYuzde:N2} yükseldi ve 5-periyotluk hareketli ortalamanın ({sma:N2} ₺) üzerinde seyrediyor. Kısa vadede kademeli alış/stok tutma avantajlı.";
            }
            else if (degisimYuzde <= -0.45m && son <= sma)
            {
                sinyal = "GERİ ÇEKİLME";
                yorum = $"{urun.Ad} son {n} kayıtta %{degisimYuzde:N2} gevşedi. Uzun vadeli yatırımcılar için destek bölgesinden parçalı alım fırsatı oluşabilir.";
            }
            else
            {
                sinyal = "DENGELİ / YATAY";
                yorum = $"{urun.Ad} hareketli ortalama ({sma:N2} ₺) civarında dengeli bantta ilerliyor. Makas oranı kontrol edilerek rutin alım-satım yapılabilir.";
            }

            return new TrendAnalizSonucu
            {
                AltinKodu = urun.Kod,
                AltinAdi = urun.Ad,
                GuncelFiyat = urun.SatisFiyati,
                HareketliOrtalama = Math.Round((decimal)sma, 2),
                SonPeriyotDegisimYuzde = degisimYuzde,
                TahminiSonrakiFiyat = Math.Round((decimal)tahmin, 2),
                Sinyal = sinyal,
                GuvenYuzdesi = guven,
                OzetYorum = yorum
            };
        }

        public string GunlukPiyasaBrifingiOlustur()
        {
            var gramTrend = TrendAnaliziYap("GRAM");
            var ozet = _db.GunlukOzetGetir();
            int kritikSayi = _db.TumAltinUrunleriniGetir().Count(u => u.StokKritikMi);

            string kritikStr = kritikSayi > 0 ? $" • {kritikSayi} Kritik Stok" : " • Stoklar Güvenli";
            return $"Sinyal: {gramTrend.Sinyal} (%{gramTrend.GuvenYuzdesi}) • Gram Öngörü: {gramTrend.TahminiSonrakiFiyat:N2} ₺ • Bugün: {ozet.BugunkuIslemSayisi} İşlem / {ozet.BugunkuSatisCirosu:N0} ₺{kritikStr}";
        }

        /// <summary>
        /// Doğal Türkçe POS komutunu sepet kalemlerine çevirir.
        /// Örnek: "2 çeyrek ve 14.5 gram 22 ayar bilezik %5 işçilik ekle"
        /// </summary>
        public List<AkilliSepetOgesi> AkilliSepetAyristir(string dogalDilKomut)
        {
            var sonuc = new List<AkilliSepetOgesi>();
            if (string.IsNullOrWhiteSpace(dogalDilKomut)) return sonuc;

            string temiz = dogalDilKomut.ToLower(new CultureInfo("tr-TR")).Trim();
            // Küçük harfli sayı kelimelerini rakama çevir
            var sayiKelimeleri = new Dictionary<string, string>
            {
                ["bir "] = "1 ", ["iki "] = "2 ", ["üç "] = "3 ", ["uc "] = "3 ",
                ["dört "] = "4 ", ["dort "] = "4 ", ["beş "] = "5 ", ["bes "] = "5 ",
                ["altı "] = "6 ", ["alti "] = "6 ", ["yedi "] = "7 ", ["sekiz "] = "8 ",
                ["dokuz "] = "9 ", ["on "] = "10 "
            };
            foreach (var kv in sayiKelimeleri)
                temiz = Regex.Replace(temiz, $@"\b{kv.Key.Trim()}\b", kv.Value.Trim());

            // "ve", ",", "+", ";" ile parçala
            string[] parcalar = Regex.Split(temiz, @"\bve\b|[,+;]");

            foreach (string ham in parcalar)
            {
                string p = ham.Trim();
                if (string.IsNullOrWhiteSpace(p)) continue;

                // Opsiyonel işçilik oranı yakala (%5, %12.5, yuzde 8)
                decimal ozelIscilik = -1m;
                var iscMatch = Regex.Match(p, @"(?:%|yüzde\s*)(\d+(?:[.,]\d+)?)");
                if (iscMatch.Success)
                {
                    string rawIsc = iscMatch.Groups[1].Value.Replace(",", ".");
                    decimal.TryParse(rawIsc, NumberStyles.Any, CultureInfo.InvariantCulture, out ozelIscilik);
                    p = p.Remove(iscMatch.Index, iscMatch.Length);
                }

                // Ürün türünü tespit et
                string kod = null;
                if (p.Contains("çeyrek") || p.Contains("ceyrek")) kod = "CEYREK";
                else if (p.Contains("yarım") || p.Contains("yarim")) kod = "YARIM";
                else if (p.Contains("cumhuriyet") || p.Contains("ata")) kod = "CUMHURIYET";
                else if (p.Contains("reşat") || p.Contains("resat")) kod = "RESAT";
                else if (p.Contains("tam")) kod = "TAM";
                else if (p.Contains("22") || p.Contains("bilezik") || p.Contains("burma")) kod = "BILEZIK22";
                else if (p.Contains("18")) kod = "TAKI18";
                else if (p.Contains("14") || p.Contains("yüzük") || p.Contains("yuzuk") || p.Contains("kolye") || p.Contains("küpe") || p.Contains("kupe")) kod = "TAKI14";
                else if (p.Contains("has")) kod = "HAS";
                else if (p.Contains("gram") || p.Contains("gr") || p.Contains("24")) kod = "GRAM";

                if (kod == null) continue;

                // Ayar sayılarını (24, 22, 18, 14) miktar sanmamak için temizle
                string miktarMetni = Regex.Replace(p, @"\b(24|22|18|14)\s*(ayar|k|kt)\b", "", RegexOptions.IgnoreCase);
                miktarMetni = Regex.Replace(miktarMetni, @"\b(22|18|14)\b(?=\s*(bilezik|altın|altin|takı|taki|yüzük|yuzuk|kolye))", "", RegexOptions.IgnoreCase);

                var numMatch = Regex.Match(miktarMetni, @"(\d+(?:[.,]\d+)?)");
                decimal miktar = 1m;
                if (numMatch.Success)
                {
                    string raw = numMatch.Groups[1].Value.Replace(",", ".");
                    if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed) && parsed > 0)
                        miktar = parsed;
                }

                var urun = _db.AltinUrunuGetirKodla(kod);
                if (urun == null) continue;

                sonuc.Add(new AkilliSepetOgesi
                {
                    AltinKodu = kod,
                    Miktar = miktar,
                    IscilikOrani = ozelIscilik >= 0 ? ozelIscilik : urun.VarsayilanIscilikOrani,
                    KaynakMetin = ham.Trim()
                });
            }

            return sonuc;
        }

        public async Task<AiSohbetMesaji> DanismanaSorAsync(string kullaniciSorusu, CancellationToken ct = default)
        {
            var sw = Stopwatch.StartNew();
            var ayarlar = _db.AyarlariGetir();
            string baglam = CanliVeritabaniBaglamiOlustur();

            // Kullanıcı bulut/yerel LLM yapılandırdıysa önce gerçek LLM dene
            if (ayarlar.Saglayici != AiSaglayiciTuru.YerlesikAkilliMotor)
            {
                try
                {
                    string llmYanit = ayarlar.Saglayici switch
                    {
                        AiSaglayiciTuru.GeminiBulut when !string.IsNullOrWhiteSpace(ayarlar.ApiAnahtari)
                            => await GeminiSorAsync(ayarlar, baglam, kullaniciSorusu, ct).ConfigureAwait(false),
                        AiSaglayiciTuru.OpenAiBulut when !string.IsNullOrWhiteSpace(ayarlar.ApiAnahtari)
                            => await OpenAiUyumluSorAsync(ayarlar, baglam, kullaniciSorusu, "https://api.openai.com/v1/chat/completions", "gpt-4o-mini", ct).ConfigureAwait(false),
                        AiSaglayiciTuru.GroqBulut when !string.IsNullOrWhiteSpace(ayarlar.ApiAnahtari)
                            => await OpenAiUyumluSorAsync(ayarlar, baglam, kullaniciSorusu, "https://api.groq.com/openai/v1/chat/completions", "llama-3.3-70b-versatile", ct).ConfigureAwait(false),
                        AiSaglayiciTuru.DeepSeekBulut when !string.IsNullOrWhiteSpace(ayarlar.ApiAnahtari)
                            => await OpenAiUyumluSorAsync(ayarlar, baglam, kullaniciSorusu, "https://api.deepseek.com/v1/chat/completions", "deepseek-chat", ct).ConfigureAwait(false),
                        AiSaglayiciTuru.OllamaYerel
                            => await OllamaSorAsync(ayarlar, baglam, kullaniciSorusu, ct).ConfigureAwait(false),
                        _ => null
                    };

                    if (!string.IsNullOrWhiteSpace(llmYanit))
                    {
                        sw.Stop();
                        return new AiSohbetMesaji
                        {
                            Gonderen = "Keklik AI",
                            YapayZekaMi = true,
                            Icerik = llmYanit.Trim(),
                            Zaman = DateTime.Now,
                            MotorEtiketi = $"{ayarlar.Saglayici} ({ayarlar.ModelAdi})",
                            GecikmeMs = sw.ElapsedMilliseconds
                        };
                    }
                }
                catch
                {
                    // Bulut hata verirse sessizce yerleşik akıllı kuyumcu motoruna geç
                }
            }

            // Yerleşik Akıllı Kuyumcu Analiz Motoru (Her zaman %100 çalışır)
            string yerelYanit = YerlesikKuyumcuAnaliziUret(kullaniciSorusu);
            sw.Stop();
            return new AiSohbetMesaji
            {
                Gonderen = "Keklik AI",
                YapayZekaMi = true,
                Icerik = yerelYanit,
                Zaman = DateTime.Now,
                MotorEtiketi = "Keklik Kuyumculuk AI Motoru (Canlı DB)",
                GecikmeMs = sw.ElapsedMilliseconds
            };
        }

        private string CanliVeritabaniBaglamiOlustur()
        {
            var urunler = _db.TumAltinUrunleriniGetir();
            var ozet = _db.GunlukOzetGetir();
            var gramTrend = TrendAnaliziYap("GRAM");
            var ceyrekTrend = TrendAnaliziYap("CEYREK");

            var sb = new StringBuilder();
            sb.AppendLine("Sen 'Aurelia AI Kuyumculuk' otomasyonunun veritabanına bağlı akıllı kuyumcu ve finans danışmanısın.");
            sb.AppendLine("Cevaplarını net, profesyonel, Türkçe ve rakamlarla destekli ver.");
            sb.AppendLine("--- CANLI KURLAR VE STOKLAR ---");
            foreach (var u in urunler)
            {
                sb.AppendLine($"- {u.Ad} ({u.Kod}, {u.Ayar}K): Alış {u.AlisFiyati:N2} ₺ | Satış {u.SatisFiyati:N2} ₺ | İşçilik %{u.VarsayilanIscilikOrani:N1} | Stok: {u.StokMiktari:N2} {u.Birim} {(u.StokKritikMi ? "[KRİTİK]" : "")}");
            }
            sb.AppendLine("--- GÜNLÜK KASA ÖZETİ ---");
            sb.AppendLine($"İşlem Sayısı: {ozet.BugunkuIslemSayisi} | Satış Cirosu: {ozet.BugunkuSatisCirosu:N2} ₺ | Bozdurma: {ozet.BugunkuBozdurmaTutari:N2} ₺ | Tahmini Kâr: {ozet.TahminiKar:N2} ₺ | En Çok Satan: {ozet.EnCokSatanAltin}");
            sb.AppendLine("--- TEKNİK TREND ---");
            sb.AppendLine($"Gram Altın: {gramTrend.Sinyal} (Değişim %{gramTrend.SonPeriyotDegisimYuzde:N2}, SMA {gramTrend.HareketliOrtalama:N2} ₺, Öngörü {gramTrend.TahminiSonrakiFiyat:N2} ₺)");
            sb.AppendLine($"Çeyrek Altın: {ceyrekTrend.Sinyal} (Değişim %{ceyrekTrend.SonPeriyotDegisimYuzde:N2}, Öngörü {ceyrekTrend.TahminiSonrakiFiyat:N2} ₺)");
            return sb.ToString();
        }

        private async Task<string> GeminiSorAsync(AiAyarlari ayar, string baglam, string soru, CancellationToken ct)
        {
            string model = string.IsNullOrWhiteSpace(ayar.ModelAdi) ? "gemini-2.5-flash" : ayar.ModelAdi.Trim();
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={ayar.ApiAnahtari.Trim()}";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = baglam + "\n\nKULLANICI SORUSU:\n" + soru } }
                    }
                }
            };

            string json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var resp = await _httpClient.PostAsync(url, content, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            string body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();
        }

        private async Task<string> OpenAiUyumluSorAsync(AiAyarlari ayar, string baglam, string soru, string varsayilanUrl, string varsayilanModel, CancellationToken ct)
        {
            string url = string.IsNullOrWhiteSpace(ayar.EndpointUrl) || ayar.EndpointUrl.Contains("googleapis")
                ? varsayilanUrl
                : ayar.EndpointUrl.Trim();

            var payload = new
            {
                model = string.IsNullOrWhiteSpace(ayar.ModelAdi) ? varsayilanModel : ayar.ModelAdi.Trim(),
                messages = new[]
                {
                    new { role = "system", content = baglam },
                    new { role = "user", content = soru }
                },
                temperature = 0.5
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ayar.ApiAnahtari.Trim());
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await _httpClient.SendAsync(req, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            string body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();
        }

        private async Task<string> OllamaSorAsync(AiAyarlari ayar, string baglam, string soru, CancellationToken ct)
        {
            string url = string.IsNullOrWhiteSpace(ayar.EndpointUrl)
                ? "http://localhost:11434/api/chat"
                : ayar.EndpointUrl.Trim();

            var payload = new
            {
                model = string.IsNullOrWhiteSpace(ayar.ModelAdi) ? "llama3.2" : ayar.ModelAdi.Trim(),
                stream = false,
                messages = new[]
                {
                    new { role = "system", content = baglam },
                    new { role = "user", content = soru }
                }
            };

            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var resp = await _httpClient.PostAsync(url, content, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            string body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("message").GetProperty("content").GetString();
        }

        /// <summary>
        /// Canlı SQLite veritabanını analiz ederek gerçek rakamlarla yanıt üreten yerleşik uzman sistem.
        /// </summary>
        private string YerlesikKuyumcuAnaliziUret(string soru)
        {
            string s = (soru ?? "").ToLower(new CultureInfo("tr-TR"));
            var urunler = _db.TumAltinUrunleriniGetir();
            var ozet = _db.GunlukOzetGetir();

            // 1) Bütçe / Yatırım Önerisi (Örn: "50.000 TL bütçe", "100 bin tl ile ne alayım")
            if (s.Contains("bütçe") || s.Contains("butce") || s.Contains("yatırım") || s.Contains("yatirim")
                || s.Contains("öner") || s.Contains("oner") || s.Contains("ne al") || s.Contains("tl"))
            {
                decimal butce = ButceCikar(s);
                if (butce >= 2000m)
                {
                    return ButceSepetiOnerisiUret(butce, urunler);
                }
            }

            // 2) Takas / Bozdurma Hesabı (Örn: "15 gram 22 ayar bilezik bozdurup çeyrek almak")
            if (s.Contains("bozdur") || s.Contains("takas") || s.Contains("fark") || s.Contains("değiştir"))
            {
                return TakasHesabiUret(s, urunler);
            }

            // 3) Stok & Tedarik Analizi
            if (s.Contains("stok") || s.Contains("kritik") || s.Contains("tedarik") || s.Contains("eksik"))
            {
                return StokRaporuUret(urunler, ozet);
            }

            // 4) Günlük Ciro / Kâr / Kasa Analizi
            if (s.Contains("ciro") || s.Contains("kâr") || s.Contains("kar") || s.Contains("satış") || s.Contains("satis") || s.Contains("kasa") || s.Contains("bugün"))
            {
                return GunlukKasaAnaliziUret(ozet);
            }

            // 5) Piyasa Trend & Fiyat Tahmini
            if (s.Contains("trend") || s.Contains("tahmin") || s.Contains("analiz") || s.Contains("yüksel") || s.Contains("düş") || s.Contains("piyasa") || s.Contains("fiyat"))
            {
                return PiyasaTrendRaporuUret();
            }

            // Genel akıllı özet + rehber
            var gram = urunler.FirstOrDefault(u => u.Kod == "GRAM");
            var ceyrek = urunler.FirstOrDefault(u => u.Kod == "CEYREK");
            var bilezik = urunler.FirstOrDefault(u => u.Kod == "BILEZIK22");

            return
$@"📊 AURELIA AI — CANLI KUYUMCU DANIŞMANI

Güncel Anlık Kurlar (Veritabanı):
• Gram Altın (24K): Alış {gram?.AlisFiyati:N2} ₺ / Satış {gram?.SatisFiyati:N2} ₺
• Çeyrek Altın: Alış {ceyrek?.AlisFiyati:N2} ₺ / Satış {ceyrek?.SatisFiyati:N2} ₺
• 22 Ayar Bilezik: Alış {bilezik?.AlisFiyati:N2} ₺ / Satış {bilezik?.SatisFiyati:N2} ₺

Bana şu tarz sorular sorabilirsin (hepsi canlı veritabanından hesaplanır):
1) ""50.000 TL bütçe ile işçilik kaybı en az hangi altınları önereyim?""
2) ""15 gram 22 ayar bilezik bozdurup yerine çeyrek almak isteyen müşteriye ne kadar fark çıkar?""
3) ""Bugünkü satış cirosu, kâr ve en çok satan ürün analizini çıkar.""
4) ""Kritik stok seviyesindeki altınlar hangileri, ne kadar tedarik bütçesi lazım?""
5) ""Gram ve çeyrek altın için kısa vadeli trend tahmini yap.""";
        }

        private static decimal ButceCikar(string metin)
        {
            var binMatch = Regex.Match(metin, @"(\d+(?:[.,]\d+)?)\s*bin");
            if (binMatch.Success)
            {
                string raw = binMatch.Groups[1].Value.Replace(",", ".");
                if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v))
                    return v * 1000m;
            }

            var match = Regex.Match(metin, @"(\d{1,3}(?:\.\d{3})+|\d{4,9})");
            if (match.Success)
            {
                string raw = match.Groups[1].Value.Replace(".", "");
                if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v))
                    return v;
            }
            return 50000m; // Varsayılan örnek bütçe
        }

        private static string ButceSepetiOnerisiUret(decimal butce, List<AltinUrunu> urunler)
        {
            var gram = urunler.FirstOrDefault(u => u.Kod == "GRAM");
            var ceyrek = urunler.FirstOrDefault(u => u.Kod == "CEYREK");
            var tam = urunler.FirstOrDefault(u => u.Kod == "TAM");
            var bilezik = urunler.FirstOrDefault(u => u.Kod == "BILEZIK22");

            if (gram == null || ceyrek == null) return "Kur verileri yüklenemedi.";

            // Strateji 1: Minimum işçilik kaybı (Tam + Çeyrek + Gram tamamlama)
            decimal kalan1 = butce;
            int tamAdet = tam != null ? (int)(kalan1 / tam.SatisFiyati) : 0;
            kalan1 -= tamAdet * (tam?.SatisFiyati ?? 0);
            int ceyrekAdet = (int)(kalan1 / ceyrek.SatisFiyati);
            kalan1 -= ceyrekAdet * ceyrek.SatisFiyati;
            decimal gramAdet = Math.Floor((kalan1 / gram.SatisFiyati) * 10m) / 10m;
            kalan1 -= gramAdet * gram.SatisFiyati;

            // Strateji 2: Saf 24K Gram Altın (En yüksek likidite)
            decimal safGram = Math.Floor((butce / gram.SatisFiyati) * 100m) / 100m;
            decimal safKalan = butce - (safGram * gram.SatisFiyati);

            // Strateji 3: Kullanım + Yatırım (22 Ayar Bilezik)
            decimal bilezikBirim = bilezik != null ? bilezik.SatisFiyati * (1m + bilezik.VarsayilanIscilikOrani / 100m) : 3400m;
            decimal bilezikGr = Math.Floor((butce / bilezikBirim) * 10m) / 10m;
            decimal bilezikIscilikKaybi = bilezik != null ? Math.Round(bilezikGr * (bilezikBirim - bilezik.AlisFiyati), 2) : 0m;

            var sb = new StringBuilder();
            sb.AppendLine($"💎 {butce:N2} ₺ BÜTÇE İÇİN AI YATIRIM & SEPET OPTİMİZASYONU");
            sb.AppendLine();
            sb.AppendLine("1️⃣ EN DÜŞÜK MAKAS / DENGELİ SARRAFİYE SEPETİ (ÖNERİLEN):");
            if (tamAdet > 0) sb.AppendLine($"   • {tamAdet} Adet Tam Altın ({tamAdet * tam.SatisFiyati:N2} ₺)");
            if (ceyrekAdet > 0) sb.AppendLine($"   • {ceyrekAdet} Adet Çeyrek Altın ({ceyrekAdet * ceyrek.SatisFiyati:N2} ₺)");
            if (gramAdet > 0) sb.AppendLine($"   • {gramAdet:N1} gr 24K Gram Altın ({gramAdet * gram.SatisFiyati:N2} ₺)");
            sb.AppendLine($"   → Toplam Kullanılan: {butce - kalan1:N2} ₺ | Kalan Nakit: {kalan1:N2} ₺");
            sb.AppendLine();
            sb.AppendLine("2️⃣ MAKSİMUM LİKİDİTE (SAF 24K GRAM ALTIN):");
            sb.AppendLine($"   • {safGram:N2} gr Gram Altın ({safGram * gram.SatisFiyati:N2} ₺) | Kalan: {safKalan:N2} ₺");
            sb.AppendLine($"   → İşçilik kaybı minimumdur, istenildiği an parça parça bozdurulabilir.");
            sb.AppendLine();
            sb.AppendLine("3️⃣ HEM KULLANIM HEM BİRİKİM (22 AYAR BİLEZİK):");
            sb.AppendLine($"   • Yaklaşık {bilezikGr:N1} gr 22 Ayar Bilezik (İşçilik dahil birim ~{bilezikBirim:N2} ₺)");
            sb.AppendLine($"   → Not: Anlık bozdurmada makas + işçilik farkı ~{bilezikIscilikKaybi:N2} ₺'dir; orta/uzun vade için uygundur.");
            return sb.ToString();
        }

        private string TakasHesabiUret(string soru, List<AltinUrunu> urunler)
        {
            var ogeler = AkilliSepetAyristir(soru);
            var bozdurulacak = ogeler.FirstOrDefault() ?? new AkilliSepetOgesi { AltinKodu = "BILEZIK22", Miktar = 15m };
            var kaynakUrun = urunler.FirstOrDefault(u => u.Kod == bozdurulacak.AltinKodu) ?? urunler.First();

            string hedefKod = soru.Contains("çeyrek") || soru.Contains("ceyrek") ? "CEYREK"
                : soru.Contains("yarım") || soru.Contains("yarim") ? "YARIM"
                : soru.Contains("tam") ? "TAM"
                : soru.Contains("cumhuriyet") ? "CUMHURIYET"
                : "GRAM";
            var hedefUrun = urunler.FirstOrDefault(u => u.Kod == hedefKod) ?? urunler.First();

            decimal bozdurmaTutari = kaynakUrun.AlisTutariHesapla(bozdurulacak.Miktar);
            int hedefAdet = hedefUrun.Birim == "Adet"
                ? (int)(bozdurmaTutari / hedefUrun.SatisFiyati)
                : 0;
            decimal hedefMiktar = hedefUrun.Birim == "Adet"
                ? hedefAdet
                : Math.Floor((bozdurmaTutari / hedefUrun.SatisFiyati) * 100m) / 100m;
            decimal hedefTutar = hedefMiktar > 0 ? hedefUrun.SatisTutariHesapla(hedefMiktar, 0m) : 0m;
            decimal musteriyeNakitFark = Math.Round(bozdurmaTutari - hedefTutar, 2);

            return
$@"🔄 AI BOZDURMA & TAKAS HESAPLAMASI

• Müşteriden Alınan (Bozdurma): {bozdurulacak.Miktar:N2} {kaynakUrun.Birim} {kaynakUrun.Ad}
  Alış Kuru: {kaynakUrun.AlisFiyati:N2} ₺ → Toplam Bozdurma Değeri: {bozdurmaTutari:N2} ₺

• Müşteriye Verilebilecek ({hedefUrun.Ad} — Satış Kuru: {hedefUrun.SatisFiyati:N2} ₺):
  → {hedefMiktar:N2} {hedefUrun.Birim} {hedefUrun.Ad} ({hedefTutar:N2} ₺)
  → Müşteriye İade Edilecek Nakit Fark: {musteriyeNakitFark:N2} ₺

💡 Kasiyer İpucu: Müşteri nakit fark üzerine {Math.Max(0, hedefUrun.SatisFiyati - musteriyeNakitFark):N2} ₺ daha eklerse +1 {hedefUrun.Birim} daha alabilir.";
        }

        private static string StokRaporuUret(List<AltinUrunu> urunler, GunlukOzetDto ozet)
        {
            var kritik = urunler.Where(u => u.StokKritikMi).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("📦 AI STOK & TEDARİK ANALİZİ");
            sb.AppendLine($"• Kasa Toplam Altın Stok Değeri (Alış Maliyeti): {ozet.ToplamStokDegeri:N2} ₺");
            sb.AppendLine($"• Kritik Seviyedeki Ürün Sayısı: {kritik.Count}");
            sb.AppendLine();

            if (kritik.Count == 0)
            {
                sb.AppendLine("✅ Tüm altın türlerinde stoklar kritik eşiğin üzerinde.");
            }
            else
            {
                decimal toplamTedarik = 0m;
                sb.AppendLine("⚠️ ACİL TEDARİK ÖNERİSİ:");
                foreach (var k in kritik)
                {
                    decimal hedefTakviye = Math.Max(5m, (k.KritikStokEsigi * 2m) - k.StokMiktari);
                    decimal maliyet = Math.Round(hedefTakviye * k.AlisFiyati, 2);
                    toplamTedarik += maliyet;
                    sb.AppendLine($"  • {k.Ad}: Mevcut {k.StokMiktari:N1} {k.Birim} (Eşik: {k.KritikStokEsigi:N0}) → Önerilen Alım: +{hedefTakviye:N0} {k.Birim} (~{maliyet:N2} ₺)");
                }
                sb.AppendLine();
                sb.AppendLine($"💰 Toplam Önerilen Tedarik Sermayesi: {toplamTedarik:N2} ₺");
            }
            return sb.ToString();
        }

        private string GunlukKasaAnaliziUret(GunlukOzetDto ozet)
        {
            var dagilim = _db.SatisDagiliminiGetir();
            var sb = new StringBuilder();
            sb.AppendLine("📈 AI GÜNLÜK CİRO & KÂRLILIK RAPORU");
            sb.AppendLine($"• Bugünkü Toplam İşlem: {ozet.BugunkuIslemSayisi} adet");
            sb.AppendLine($"• Satış Cirosu: {ozet.BugunkuSatisCirosu:N2} ₺");
            sb.AppendLine($"• Bozdurma (Alış) Ödemesi: {ozet.BugunkuBozdurmaTutari:N2} ₺");
            sb.AppendLine($"• Net Kasa Nakit Akışı: {ozet.NetKasaAkisi:N2} ₺");
            sb.AppendLine($"• Tahmini İşçilik + Makas Kârı: {ozet.TahminiKar:N2} ₺");
            sb.AppendLine($"• En Çok Talep Gören Ürün: {ozet.EnCokSatanAltin}");
            if (dagilim.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("🏆 En Yüksek Cirolu İlk 3 Altın Türü:");
                foreach (var d in dagilim.Take(3))
                    sb.AppendLine($"  • {d.AltinAdi}: {d.ToplamTutar:N2} ₺ ({d.ToplamMiktar:N2} birim)");
            }
            return sb.ToString();
        }

        private string PiyasaTrendRaporuUret()
        {
            var kodlar = new[] { "GRAM", "CEYREK", "BILEZIK22", "CUMHURIYET" };
            var sb = new StringBuilder();
            sb.AppendLine("📉 AI TEKNİK PİYASA & TREND TAHMİNİ (Lineer Regresyon + 5-Periyot SMA)");
            sb.AppendLine();
            foreach (string kod in kodlar)
            {
                var t = TrendAnaliziYap(kod);
                sb.AppendLine($"🔹 {t.AltinAdi}: {t.Sinyal} (Güven: %{t.GuvenYuzdesi})");
                sb.AppendLine($"   Güncel: {t.GuncelFiyat:N2} ₺ | SMA(5): {t.HareketliOrtalama:N2} ₺ | Değişim: %{t.SonPeriyotDegisimYuzde:N2} | Kısa Vade Öngörü: {t.TahminiSonrakiFiyat:N2} ₺");
            }
            sb.AppendLine();
            sb.AppendLine("ℹ️ Not: Bu analiz SQLite KurGecmisi tablosundaki gerçek zaman serisi verilerinden istatistiksel olarak hesaplanır; yatırım tavsiyesi değildir.");
            return sb.ToString();
        }
    }
}
