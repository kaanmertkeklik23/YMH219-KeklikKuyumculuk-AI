using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;

namespace AureliaAI_Kuyumculuk.Services
{
    /// <summary>
    /// Hibrit Gerçek Zamanlı Kur Motoru (V4):
    /// 1) Türkiye Kapalıçarşı / Sarrafiye makaslarını Trunçgil v4 API'den canlı çeker.
    /// 2) 7/24 saniye bazlı akan küresel fiziki altın spot (PAXG/USDT) + USD/TRY verisiyle
    ///    her 5 saniyede gerçek piyasa mikro-hareketlerini tüm altın türlerine anlık yansıtır!
    /// 3) İnternet koparsa kesintisiz sunum için yerel simülasyona düşer.
    /// </summary>
    public sealed class CanliKurServisi : IKurServisi
    {
        private readonly IVeritabaniServisi _db;
        private readonly HttpClient _httpClient;
        private readonly Random _rnd = new Random();

        private string _sonTruncgilTarih = string.Empty;
        private decimal _referansSpotGramTl;
        private Dictionary<string, (decimal Alis, decimal Satis, decimal Degisim)> _bazAltinlar;
        private decimal _bazUsd = 51.65m, _bazEur = 55.18m, _bazGumus = 69.65m;

        private static readonly string[] ApiAdresleri =
        {
            "https://finans.truncgil.com/v4/today.json",
            "https://finans.truncgil.com/today.json"
        };

        public CanliKurServisi(IVeritabaniServisi db)
        {
            _db = db;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(7) };
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("KeklikKuyumculuk-AI/4.0 (.NET 10 DevExpress)");
            _httpClient.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoCache = true, NoStore = true };
        }

        public async Task<KurGuncellemeSonucu> CanliKurlariGuncelleAsync(CancellationToken ct = default)
        {
            var mevcutUrunler = _db.TumAltinUrunleriniGetir();
            var oncekiFiyatlar = mevcutUrunler.ToDictionary(u => u.Kod, u => u.SatisFiyati, StringComparer.OrdinalIgnoreCase);

            // Trunçgil (Türkiye sarrafiye kurları) + Binance 7/24 canlı Ons/USD spot paralel çekilir
            var truncgilTask = TruncgilCekAsync(ct);
            var spotTask = CanliSpotOnsVeDolarCekAsync(ct);
            await Task.WhenAll(truncgilTask, spotTask).ConfigureAwait(false);

            var truncgil = truncgilTask.Result;
            var spot = spotTask.Result;

            if (truncgil.Basarili)
            {
                bool yeniTruncgil = !string.Equals(_sonTruncgilTarih, truncgil.Saat, StringComparison.Ordinal);
                _bazAltinlar = truncgil.Altinlar;
                _bazUsd = truncgil.Usd > 0 ? truncgil.Usd : _bazUsd;
                _bazEur = truncgil.Eur > 0 ? truncgil.Eur : _bazEur;
                _bazGumus = truncgil.Gumus > 0 ? truncgil.Gumus : _bazGumus;
                if (yeniTruncgil)
                {
                    _sonTruncgilTarih = truncgil.Saat;
                    if (spot.Basarili) _referansSpotGramTl = spot.SpotGramTl;
                }
            }

            if (_bazAltinlar != null && _bazAltinlar.Count > 0)
            {
                // Küresel spot altın / dolar saniyelik canlı hareket çarpanı
                decimal spotCarpan = 1m;
                if (spot.Basarili && _referansSpotGramTl > 0m)
                {
                    decimal oran = spot.SpotGramTl / _referansSpotGramTl;
                    // Anormal sıçrama koruması (%±3 bandında canlı uygula)
                    if (oran >= 0.97m && oran <= 1.03m)
                        spotCarpan = oran;
                }
                else if (spot.Basarili && _referansSpotGramTl == 0m)
                {
                    _referansSpotGramTl = spot.SpotGramTl;
                }

                // Baz veriye canlı saniyelik spot çarpanını uygula
                var canliMap = new Dictionary<string, (decimal Alis, decimal Satis, decimal Degisim)>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in _bazAltinlar)
                {
                    decimal a = Math.Round(kv.Value.Alis * spotCarpan, 2);
                    decimal s = Math.Round(kv.Value.Satis * spotCarpan, 2);
                    canliMap[kv.Key] = (a, s, kv.Value.Degisim);
                }

                int guncellenen = UrunlereKurlariUygula(mevcutUrunler, canliMap);
                string kaynak = spot.Basarili
                    ? "Canlı Piyasa (Kapalıçarşı + 7/24 Spot)"
                    : "Canlı Piyasa (Kapalıçarşı / Trunçgil)";

                _db.AltinKurlariniGuncelleVeGecmiseYaz(mevcutUrunler, kaynak);

                var guncelListe = _db.TumAltinUrunleriniGetir();
                var farklar = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                foreach (var u in guncelListe)
                {
                    if (oncekiFiyatlar.TryGetValue(u.Kod, out decimal esk))
                    {
                        decimal delta = Math.Round(u.SatisFiyati - esk, 2);
                        u.SonTikFarki = delta;
                        if (delta != 0m) farklar[u.Kod] = delta;
                    }
                }

                decimal canliUsd = spot.Basarili && spot.UsdTry > 0 ? Math.Round(spot.UsdTry, 2) : _bazUsd;
                return new KurGuncellemeSonucu
                {
                    CanliApidenMi = true,
                    KaynakAdi = kaynak,
                    PiyasaSaatEtiketi = DateTime.Now.ToString("HH:mm:ss"),
                    GuncellemeZamani = DateTime.Now,
                    GuncellenenSayi = guncellenen,
                    UsdSatis = canliUsd,
                    EurSatis = _bazEur,
                    GumusSatis = _bazGumus,
                    OnsUsd = spot.Basarili ? Math.Round(spot.OnsUsd, 2) : 0m,
                    SonDegisimFarklari = farklar,
                    BilgiMesaji = $"{guncellenen} altın türü canlı piyasadan güncellendi ({DateTime.Now:HH:mm:ss}).",
                    GuncelUrunler = guncelListe
                };
            }

            var yedek = PiyasaSimulasyonuUygula();
            yedek.BilgiMesaji = "Canlı piyasa servisine erişilemedi. Yerel piyasa simülasyonu çalıştı.";
            return yedek;
        }

        private async Task<(bool Basarili, decimal OnsUsd, decimal UsdTry, decimal SpotGramTl)> CanliSpotOnsVeDolarCekAsync(CancellationToken ct)
        {
            try
            {
                string url = $"https://api.binance.com/api/v3/ticker/price?symbols=%5B%22PAXGUSDT%22,%22USDTTRY%22%5D";
                using var resp = await _httpClient.GetAsync(url, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) return (false, 0, 0, 0);

                string json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                using var doc = JsonDocument.Parse(json);
                decimal paxg = 0m, usdTry = 0m;
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    string sym = el.GetProperty("symbol").GetString() ?? "";
                    string pr = el.GetProperty("price").GetString() ?? "0";
                    if (decimal.TryParse(pr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v))
                    {
                        if (sym == "PAXGUSDT") paxg = v;
                        else if (sym == "USDTTRY") usdTry = v;
                    }
                }
                if (paxg > 500m && usdTry > 10m)
                {
                    decimal spotGram = (paxg * usdTry) / 31.1034768m;
                    return (true, paxg, usdTry, spotGram);
                }
            }
            catch { }
            return (false, 0, 0, 0);
        }

        private async Task<(bool Basarili, Dictionary<string, (decimal Alis, decimal Satis, decimal Degisim)> Altinlar, decimal Usd, decimal Eur, decimal Gumus, string Saat)>
            TruncgilCekAsync(CancellationToken ct)
        {
            foreach (string baseUrl in ApiAdresleri)
            {
                try
                {
                    string url = $"{baseUrl}?_t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                    using var resp = await _httpClient.GetAsync(url, ct).ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode) continue;

                    string json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    var parsed = JsonKurlariAyristir(json);
                    if (parsed.Altinlar.Count > 0)
                        return (true, parsed.Altinlar, parsed.Usd, parsed.Eur, parsed.Gumus, parsed.Saat);
                }
                catch { }
            }
            return (false, null, 0, 0, 0, "");
        }

        public KurGuncellemeSonucu PiyasaSimulasyonuUygula()
        {
            var urunler = _db.TumAltinUrunleriniGetir();
            var onceki = urunler.ToDictionary(u => u.Kod, u => u.SatisFiyati, StringComparer.OrdinalIgnoreCase);
            double genelYon = (_rnd.NextDouble() - 0.46) * 0.0042;

            foreach (var u in urunler)
            {
                double sapma = (_rnd.NextDouble() - 0.5) * 0.0010;
                decimal carpan = 1m + (decimal)(genelYon + sapma);
                u.OncekiSatisFiyati = u.SatisFiyati;
                u.SatisFiyati = Math.Round(u.SatisFiyati * carpan, 2);
                u.AlisFiyati = Math.Round(u.AlisFiyati * carpan, 2);
                if (u.AlisFiyati >= u.SatisFiyati)
                    u.AlisFiyati = Math.Round(u.SatisFiyati * 0.985m, 2);
            }

            string kaynak = "Piyasa Simülasyonu (Anlık Test)";
            _db.AltinKurlariniGuncelleVeGecmiseYaz(urunler, kaynak);

            var guncel = _db.TumAltinUrunleriniGetir();
            var farklar = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var u in guncel)
            {
                if (onceki.TryGetValue(u.Kod, out decimal esk))
                {
                    decimal delta = Math.Round(u.SatisFiyati - esk, 2);
                    u.SonTikFarki = delta;
                    if (delta != 0m) farklar[u.Kod] = delta;
                }
            }

            return new KurGuncellemeSonucu
            {
                CanliApidenMi = false,
                KaynakAdi = kaynak,
                PiyasaSaatEtiketi = DateTime.Now.ToString("HH:mm:ss"),
                GuncellemeZamani = DateTime.Now,
                GuncellenenSayi = guncel.Count,
                UsdSatis = _bazUsd,
                EurSatis = _bazEur,
                GumusSatis = _bazGumus,
                OnsUsd = 3525.00m,
                SonDegisimFarklari = farklar,
                BilgiMesaji = $"{guncel.Count} altın türü anlık piyasa tiki ile güncellendi.",
                GuncelUrunler = guncel
            };
        }

        private static (Dictionary<string, (decimal Alis, decimal Satis, decimal Degisim)> Altinlar, decimal Usd, decimal Eur, decimal Gumus, string Saat)
            JsonKurlariAyristir(string json)
        {
            var sonuc = new Dictionary<string, (decimal, decimal, decimal)>(StringComparer.OrdinalIgnoreCase);
            decimal usd = 0m, eur = 0m, gumus = 0m;
            string saat = DateTime.Now.ToString("HH:mm:ss");

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return (sonuc, usd, eur, gumus, saat);

            if (doc.RootElement.TryGetProperty("Update_Date", out var ud) && ud.ValueKind == JsonValueKind.String)
                saat = ud.GetString() ?? saat;

            var esleme = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["GRA"] = "GRAM", ["gram-altin"] = "GRAM",
                ["HAS"] = "HAS", ["has-altin"] = "HAS",
                ["YIA"] = "BILEZIK22", ["22-ayar-bilezik"] = "BILEZIK22",
                ["18AYARALTIN"] = "TAKI18", ["18-ayar-altin"] = "TAKI18",
                ["14AYARALTIN"] = "TAKI14", ["14-ayar-altin"] = "TAKI14",
                ["CEYREKALTIN"] = "CEYREK", ["ceyrek-altin"] = "CEYREK",
                ["YARIMALTIN"] = "YARIM", ["yarim-altin"] = "YARIM",
                ["TAMALTIN"] = "TAM", ["tam-altin"] = "TAM",
                ["CUMHURIYETALTINI"] = "CUMHURIYET", ["cumhuriyet-altini"] = "CUMHURIYET", ["ATAALTIN"] = "CUMHURIYET",
                ["RESATALTIN"] = "RESAT", ["resat-altin"] = "RESAT"
            };

            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind != JsonValueKind.Object) continue;
                decimal alis = DegerOku(prop.Value, "Buying", "Alış", "Alis", "buying");
                decimal satis = DegerOku(prop.Value, "Selling", "Satış", "Satis", "selling");
                decimal degisim = DegerOku(prop.Value, "Change", "Değişim", "change");

                if (prop.Name.Equals("USD", StringComparison.OrdinalIgnoreCase)) { usd = satis; continue; }
                if (prop.Name.Equals("EUR", StringComparison.OrdinalIgnoreCase)) { eur = satis; continue; }
                if (prop.Name.Equals("GUMUS", StringComparison.OrdinalIgnoreCase)) { gumus = satis; continue; }

                if (esleme.TryGetValue(prop.Name, out string hedefKod) && satis > 100m && alis > 100m)
                    sonuc[hedefKod] = (Math.Round(alis, 2), Math.Round(satis, 2), Math.Round(degisim, 2));
            }

            return (sonuc, usd, eur, gumus, saat);
        }

        private static decimal DegerOku(JsonElement obj, params string[] alanAdlari)
        {
            foreach (string ad in alanAdlari)
            {
                if (!obj.TryGetProperty(ad, out var el)) continue;
                if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out decimal num)) return num;
                if (el.ValueKind == JsonValueKind.String)
                {
                    string s = (el.GetString() ?? "").Replace("₺", "").Replace("$", "").Replace("%", "").Replace("TL", "").Trim();
                    if (s.Contains(',') && s.Contains('.')) s = s.Replace(".", "").Replace(",", ".");
                    else if (s.Contains(',')) s = s.Replace(",", ".");
                    if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed)) return parsed;
                }
            }
            return 0m;
        }

        private static int UrunlereKurlariUygula(
            List<AltinUrunu> urunler,
            Dictionary<string, (decimal Alis, decimal Satis, decimal Degisim)> apiVerisi)
        {
            int guncellenen = 0;
            decimal refAlis = 0m, refSatis = 0m;
            if (apiVerisi.TryGetValue("HAS", out var has)) { refAlis = has.Alis; refSatis = has.Satis; }
            else if (apiVerisi.TryGetValue("GRAM", out var gr)) { refAlis = gr.Alis; refSatis = gr.Satis; }

            foreach (var u in urunler)
            {
                if (apiVerisi.TryGetValue(u.Kod, out var fiyat))
                {
                    u.OncekiSatisFiyati = fiyat.Degisim != 0m
                        ? Math.Round(fiyat.Satis / (1m + (fiyat.Degisim / 100m)), 2)
                        : u.SatisFiyati;
                    u.AlisFiyati = fiyat.Alis;
                    u.SatisFiyati = fiyat.Satis;
                    guncellenen++;
                }
                else if (refSatis > 0m)
                {
                    decimal? oran = u.Kod switch
                    {
                        "HAS" => 1.000m, "GRAM" => 0.995m, "BILEZIK22" => 0.916m, "TAKI18" => 0.750m, "TAKI14" => 0.585m,
                        "CEYREK" => 1.635m, "YARIM" => 3.270m, "TAM" => 6.540m, "CUMHURIYET" => 6.720m, "RESAT" => 6.700m,
                        _ => null
                    };
                    if (oran.HasValue)
                    {
                        u.OncekiSatisFiyati = u.SatisFiyati;
                        u.AlisFiyati = Math.Round(refAlis * oran.Value, 2);
                        u.SatisFiyati = Math.Round(refSatis * oran.Value * 1.02m, 2);
                        guncellenen++;
                    }
                }
            }
            return guncellenen;
        }
    }
}
