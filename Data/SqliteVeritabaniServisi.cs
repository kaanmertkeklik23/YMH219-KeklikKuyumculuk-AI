using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AureliaAI_Kuyumculuk.Models;
using Microsoft.Data.Sqlite;

namespace AureliaAI_Kuyumculuk.Data
{
    /// <summary>
    /// İlişkisel SQLite veritabanı katmanı.
    /// Tabloları, Foreign Key kısıtlarını ve demo başlangıç verilerini otomatik kurar.
    /// </summary>
    public sealed class SqliteVeritabaniServisi : IVeritabaniServisi
    {
        public string VeritabaniYolu { get; }
        private readonly string _baglantiCumlesi;

        public SqliteVeritabaniServisi(string ozelYol = null)
        {
            string klasor = Path.Combine(AppContext.BaseDirectory, "Veritabani");
            Directory.CreateDirectory(klasor);
            VeritabaniYolu = string.IsNullOrWhiteSpace(ozelYol)
                ? Path.Combine(klasor, "aurelia_kuyumculuk.db")
                : ozelYol;
            _baglantiCumlesi = $"Data Source={VeritabaniYolu};Cache=Shared";
        }

        private SqliteConnection BaglantiAc()
        {
            var conn = new SqliteConnection(_baglantiCumlesi);
            conn.Open();
            using var pragma = conn.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();
            return conn;
        }

        public void VeritabaniniHazirla()
        {
            using var conn = BaglantiAc();

            string semaSql = @"
CREATE TABLE IF NOT EXISTS AltinTurleri (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Kod TEXT NOT NULL UNIQUE,
    Ad TEXT NOT NULL,
    Kategori TEXT NOT NULL,
    Ayar INTEGER NOT NULL,
    Birim TEXT NOT NULL,
    AlisFiyati REAL NOT NULL,
    SatisFiyati REAL NOT NULL,
    OncekiSatisFiyati REAL NOT NULL,
    StokMiktari REAL NOT NULL DEFAULT 0,
    KritikStokEsigi REAL NOT NULL DEFAULT 10,
    VarsayilanIscilikOrani REAL NOT NULL DEFAULT 0,
    GuncellemeZamani TEXT NOT NULL,
    Kaynak TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS KurGecmisi (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AltinKodu TEXT NOT NULL,
    AltinAdi TEXT NOT NULL,
    AlisFiyati REAL NOT NULL,
    SatisFiyati REAL NOT NULL,
    KayitZamani TEXT NOT NULL,
    Kaynak TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Musteriler (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AdSoyad TEXT NOT NULL,
    Telefon TEXT,
    TcVergiNo TEXT,
    Eposta TEXT,
    Notlar TEXT,
    KayitTarihi TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Satislar (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FisNo TEXT NOT NULL UNIQUE,
    Tarih TEXT NOT NULL,
    MusteriId INTEGER NOT NULL,
    MusteriAdi TEXT NOT NULL,
    IslemTuru TEXT NOT NULL,
    OdemeYontemi TEXT NOT NULL,
    AraToplam REAL NOT NULL,
    ToplamIscilik REAL NOT NULL,
    IndirimTutari REAL NOT NULL DEFAULT 0,
    GenelToplam REAL NOT NULL,
    KasiyerAdi TEXT NOT NULL,
    Aciklama TEXT,
    FOREIGN KEY (MusteriId) REFERENCES Musteriler(Id)
);

CREATE TABLE IF NOT EXISTS SatisKalemleri (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SatisId INTEGER NOT NULL,
    AltinUrunuId INTEGER NOT NULL,
    AltinKodu TEXT NOT NULL,
    AltinAdi TEXT NOT NULL,
    Ayar INTEGER NOT NULL,
    Birim TEXT NOT NULL,
    Miktar REAL NOT NULL,
    BirimFiyat REAL NOT NULL,
    IscilikOrani REAL NOT NULL,
    IscilikTutari REAL NOT NULL,
    AraToplam REAL NOT NULL,
    GenelTutar REAL NOT NULL,
    Aciklama TEXT,
    FOREIGN KEY (SatisId) REFERENCES Satislar(Id) ON DELETE CASCADE,
    FOREIGN KEY (AltinUrunuId) REFERENCES AltinTurleri(Id)
);

CREATE TABLE IF NOT EXISTS SistemAyarlari (
    Anahtar TEXT PRIMARY KEY,
    Deger TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Kullanicilar (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciAdi TEXT NOT NULL UNIQUE,
    AdSoyad TEXT NOT NULL,
    Rol TEXT NOT NULL,
    SifreHash TEXT NOT NULL,
    Aktif INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS EmanetKayitlari (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MusteriId INTEGER NOT NULL,
    MusteriAdi TEXT NOT NULL,
    AltinKodu TEXT NOT NULL,
    AltinAdi TEXT NOT NULL,
    Miktar REAL NOT NULL,
    Birim TEXT NOT NULL,
    Tur TEXT NOT NULL,
    KayitTarihi TEXT NOT NULL,
    TeslimEdildi INTEGER NOT NULL DEFAULT 0,
    Aciklama TEXT,
    FOREIGN KEY (MusteriId) REFERENCES Musteriler(Id)
);

CREATE TABLE IF NOT EXISTS IslemLoglari (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Tarih TEXT NOT NULL,
    KullaniciAdi TEXT NOT NULL,
    Rol TEXT NOT NULL,
    IslemTuru TEXT NOT NULL,
    Detay TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS KurAlarmlari (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AltinKodu TEXT NOT NULL,
    AltinAdi TEXT NOT NULL,
    Yon TEXT NOT NULL,
    HedefFiyat REAL NOT NULL,
    Aktif INTEGER NOT NULL DEFAULT 1,
    OlusturmaTarihi TEXT NOT NULL,
    TetiklenmeTarihi TEXT,
    Notlar TEXT
);

CREATE INDEX IF NOT EXISTS IX_KurGecmisi_Kod_Zaman ON KurGecmisi (AltinKodu, KayitZamani);
CREATE INDEX IF NOT EXISTS IX_Satislar_Tarih ON Satislar (Tarih);
CREATE INDEX IF NOT EXISTS IX_IslemLoglari_Tarih ON IslemLoglari (Tarih);
";
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = semaSql;
                cmd.ExecuteNonQuery();
            }

            BaslangicVerileriniEkle(conn);
            KullaniciVeEmanetBaslangicEkle(conn);
        }

        private void BaslangicVerileriniEkle(SqliteConnection conn)
        {
            using var kontrolCmd = conn.CreateCommand();
            kontrolCmd.CommandText = "SELECT COUNT(*) FROM AltinTurleri;";
            long adet = Convert.ToInt64(kontrolCmd.ExecuteScalar());
            if (adet > 0) return;

            using var tx = conn.BeginTransaction();
            DateTime simdi = DateTime.Now;

            var baslangicUrunleri = new (string Kod, string Ad, AltinKategorisi Kat, int Ayar, string Birim, decimal Alis, decimal Satis, decimal Onceki, decimal Stok, decimal Kritik, decimal Iscilik)[]
            {
                ("HAS",        "24 Ayar Has Altın",      AltinKategorisi.GramVeHas,       24, "Gram",  5940.00m, 5995.00m, 5955.00m, 185.50m, 30m, 0.0m),
                ("GRAM",       "Gram Altın (24K)",       AltinKategorisi.GramVeHas,       24, "Gram",  5910.00m, 5970.00m, 5930.00m, 240.00m, 40m, 0.5m),
                ("BILEZIK22",  "22 Ayar Bilezik",        AltinKategorisi.TakilikIscilikli,22, "Gram",  5390.00m, 5580.00m, 5545.00m, 310.00m, 50m, 6.0m),
                ("TAKI18",     "18 Ayar Altın Takı",     AltinKategorisi.TakilikIscilikli,18, "Gram",  4380.00m, 4620.00m, 4590.00m,  95.00m, 25m, 12.0m),
                ("TAKI14",     "14 Ayar Altın Takı",     AltinKategorisi.TakilikIscilikli,14, "Gram",  3420.00m, 3760.00m, 3735.00m, 140.00m, 30m, 15.0m),
                ("CEYREK",     "Çeyrek Altın",           AltinKategorisi.Sarrafiye,       22, "Adet",  9650.00m, 9840.00m, 9780.00m,  42.00m, 15m, 0.0m),
                ("YARIM",      "Yarım Altın",            AltinKategorisi.Sarrafiye,       22, "Adet", 19300.00m,19680.00m,19560.00m,  18.00m,  8m, 0.0m),
                ("TAM",        "Tam Altın",              AltinKategorisi.Sarrafiye,       22, "Adet", 38600.00m,39360.00m,39120.00m,  12.00m,  5m, 0.0m),
                ("CUMHURIYET", "Cumhuriyet (Ata) Altını",AltinKategorisi.Sarrafiye,       22, "Adet", 39650.00m,40450.00m,40200.00m,   4.00m,  5m, 0.0m),
                ("RESAT",      "Reşat Altını",           AltinKategorisi.Sarrafiye,       22, "Adet", 39550.00m,40350.00m,40100.00m,   3.00m,  5m, 0.0m)
            };

            foreach (var u in baslangicUrunleri)
            {
                using var ins = conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = @"
INSERT INTO AltinTurleri
(Kod, Ad, Kategori, Ayar, Birim, AlisFiyati, SatisFiyati, OncekiSatisFiyati, StokMiktari, KritikStokEsigi, VarsayilanIscilikOrani, GuncellemeZamani, Kaynak)
VALUES ($kod, $ad, $kat, $ayar, $birim, $alis, $satis, $onceki, $stok, $kritik, $iscilik, $zaman, $kaynak);";
                ins.Parameters.AddWithValue("$kod", u.Kod);
                ins.Parameters.AddWithValue("$ad", u.Ad);
                ins.Parameters.AddWithValue("$kat", u.Kat.ToString());
                ins.Parameters.AddWithValue("$ayar", u.Ayar);
                ins.Parameters.AddWithValue("$birim", u.Birim);
                ins.Parameters.AddWithValue("$alis", (double)u.Alis);
                ins.Parameters.AddWithValue("$satis", (double)u.Satis);
                ins.Parameters.AddWithValue("$onceki", (double)u.Onceki);
                ins.Parameters.AddWithValue("$stok", (double)u.Stok);
                ins.Parameters.AddWithValue("$kritik", (double)u.Kritik);
                ins.Parameters.AddWithValue("$iscilik", (double)u.Iscilik);
                ins.Parameters.AddWithValue("$zaman", simdi.ToString("O"));
                ins.Parameters.AddWithValue("$kaynak", "Başlangıç Verisi");
                ins.ExecuteNonQuery();
            }

            // Son 16 zaman dilimi için gerçekçi kur geçmişi (grafikler & AI trend analizi için)
            decimal[] dalga = { -0.024m, -0.021m, -0.018m, -0.020m, -0.015m, -0.012m, -0.014m, -0.009m, -0.007m, -0.010m, -0.005m, -0.003m, -0.004m, -0.002m, -0.001m, 0.000m };
            foreach (var u in baslangicUrunleri)
            {
                for (int i = 0; i < dalga.Length; i++)
                {
                    DateTime t = simdi.AddHours(-(dalga.Length - 1 - i) * 3);
                    decimal carpan = 1m + dalga[i];
                    decimal s = Math.Round(u.Satis * carpan, 2);
                    decimal a = Math.Round(u.Alis * carpan, 2);

                    using var hist = conn.CreateCommand();
                    hist.Transaction = tx;
                    hist.CommandText = @"
INSERT INTO KurGecmisi (AltinKodu, AltinAdi, AlisFiyati, SatisFiyati, KayitZamani, Kaynak)
VALUES ($kod, $ad, $alis, $satis, $zaman, $kaynak);";
                    hist.Parameters.AddWithValue("$kod", u.Kod);
                    hist.Parameters.AddWithValue("$ad", u.Ad);
                    hist.Parameters.AddWithValue("$alis", (double)a);
                    hist.Parameters.AddWithValue("$satis", (double)s);
                    hist.Parameters.AddWithValue("$zaman", t.ToString("O"));
                    hist.Parameters.AddWithValue("$kaynak", "Piyasa Arşivi");
                    hist.ExecuteNonQuery();
                }
            }

            // Örnek müşteriler
            var musteriler = new (string Ad, string Tel, string Tc, string Mail, string Not)[]
            {
                ("Perakende Müşteri", "-", "", "", "Hızlı tezgâh satışı"),
                ("Ahmet Yılmaz", "0532 411 23 45", "18429301842", "ahmet.yilmaz@ornek.com", "Düzenli yatırımcı"),
                ("Zeynep Karahan", "0544 820 11 90", "29104827164", "zeynep.k@ornek.com", "Düğün takı alışverişi"),
                ("Mehmet Demir", "0505 631 74 12", "37492018462", "m.demir@ornek.com", "Sarrafiye müşterisi"),
                ("Elif Aksoy", "0553 912 38 66", "49281736450", "elif.aksoy@ornek.com", "22 ayar bilezik tercihi")
            };

            foreach (var m in musteriler)
            {
                using var mc = conn.CreateCommand();
                mc.Transaction = tx;
                mc.CommandText = @"
INSERT INTO Musteriler (AdSoyad, Telefon, TcVergiNo, Eposta, Notlar, KayitTarihi)
VALUES ($ad, $tel, $tc, $mail, $not, $tarih);";
                mc.Parameters.AddWithValue("$ad", m.Ad);
                mc.Parameters.AddWithValue("$tel", m.Tel);
                mc.Parameters.AddWithValue("$tc", m.Tc);
                mc.Parameters.AddWithValue("$mail", m.Mail);
                mc.Parameters.AddWithValue("$not", m.Not);
                mc.Parameters.AddWithValue("$tarih", simdi.AddDays(-5).ToString("O"));
                mc.ExecuteNonQuery();
            }

            // Örnek satış kayıtları (tümü bugünün tarihiyle ve benzersiz fiş numarasıyla)
            DateTime gunBasi = simdi.Date.AddMinutes(10);
            DateTime t1 = simdi.AddMinutes(-90) < gunBasi ? gunBasi : simdi.AddMinutes(-90);
            DateTime t2 = simdi.AddMinutes(-60) < gunBasi ? gunBasi.AddMinutes(15) : simdi.AddMinutes(-60);
            DateTime t3 = simdi.AddMinutes(-35) < gunBasi ? gunBasi.AddMinutes(30) : simdi.AddMinutes(-35);
            DateTime t4 = simdi.AddMinutes(-15) < gunBasi ? gunBasi.AddMinutes(45) : simdi.AddMinutes(-15);

            OrnekSatisEkle(conn, tx, $"KKL-{t1:yyyyMMdd}-0001", t1, 2, "Ahmet Yılmaz", IslemTuru.Satis, OdemeYontemi.HavaleEft,
                6, "CEYREK", "Çeyrek Altın", 22, "Adet", 4m, 9840m, 0m, "Yatırım amaçlı çeyrek satışı");
            OrnekSatisEkle(conn, tx, $"KKL-{t2:yyyyMMdd}-0002", t2, 3, "Zeynep Karahan", IslemTuru.Satis, OdemeYontemi.KrediKarti,
                3, "BILEZIK22", "22 Ayar Bilezik", 22, "Gram", 18.5m, 5580m, 6m, "22 ayar burma bilezik satışı");
            OrnekSatisEkle(conn, tx, $"KKL-{t3:yyyyMMdd}-0003", t3, 4, "Mehmet Demir", IslemTuru.Satis, OdemeYontemi.Nakit,
                2, "GRAM", "Gram Altın (24K)", 24, "Gram", 10m, 5970m, 0.5m, "10 gram külçe altın");
            OrnekSatisEkle(conn, tx, $"KKL-{t4:yyyyMMdd}-0004", t4, 5, "Elif Aksoy", IslemTuru.Bozdurma, OdemeYontemi.Nakit,
                5, "TAKI14", "14 Ayar Altın Takı", 14, "Gram", 8.2m, 3420m, 0m, "14 ayar yüzük bozdurma");

            tx.Commit();
        }

        private static void OrnekSatisEkle(
            SqliteConnection conn, SqliteTransaction tx,
            string fisNo, DateTime tarih, int musteriId, string musteriAdi,
            IslemTuru tur, OdemeYontemi odeme,
            int urunId, string kod, string ad, int ayar, string birim,
            decimal miktar, decimal birimFiyat, decimal iscilikOrani, string aciklama)
        {
            decimal ara = Math.Round(miktar * birimFiyat, 2);
            decimal iscilik = tur == IslemTuru.Satis ? Math.Round(ara * (iscilikOrani / 100m), 2) : 0m;
            decimal genel = Math.Round(ara + iscilik, 2);

            using var sCmd = conn.CreateCommand();
            sCmd.Transaction = tx;
            sCmd.CommandText = @"
INSERT INTO Satislar (FisNo, Tarih, MusteriId, MusteriAdi, IslemTuru, OdemeYontemi, AraToplam, ToplamIscilik, IndirimTutari, GenelToplam, KasiyerAdi, Aciklama)
VALUES ($fis, $tarih, $mid, $mad, $tur, $odeme, $ara, $isc, 0, $genel, 'Kaan Mert KEKLİK', $aciklama);
SELECT last_insert_rowid();";
            sCmd.Parameters.AddWithValue("$fis", fisNo);
            sCmd.Parameters.AddWithValue("$tarih", tarih.ToString("O"));
            sCmd.Parameters.AddWithValue("$mid", musteriId);
            sCmd.Parameters.AddWithValue("$mad", musteriAdi);
            sCmd.Parameters.AddWithValue("$tur", tur.ToString());
            sCmd.Parameters.AddWithValue("$odeme", odeme.ToString());
            sCmd.Parameters.AddWithValue("$ara", (double)ara);
            sCmd.Parameters.AddWithValue("$isc", (double)iscilik);
            sCmd.Parameters.AddWithValue("$genel", (double)genel);
            sCmd.Parameters.AddWithValue("$aciklama", aciklama);
            long satisId = Convert.ToInt64(sCmd.ExecuteScalar());

            using var kCmd = conn.CreateCommand();
            kCmd.Transaction = tx;
            kCmd.CommandText = @"
INSERT INTO SatisKalemleri (SatisId, AltinUrunuId, AltinKodu, AltinAdi, Ayar, Birim, Miktar, BirimFiyat, IscilikOrani, IscilikTutari, AraToplam, GenelTutar, Aciklama)
VALUES ($sid, $uid, $kod, $ad, $ayar, $birim, $miktar, $bf, $io, $it, $ara, $genel, $aciklama);";
            kCmd.Parameters.AddWithValue("$sid", satisId);
            kCmd.Parameters.AddWithValue("$uid", urunId);
            kCmd.Parameters.AddWithValue("$kod", kod);
            kCmd.Parameters.AddWithValue("$ad", ad);
            kCmd.Parameters.AddWithValue("$ayar", ayar);
            kCmd.Parameters.AddWithValue("$birim", birim);
            kCmd.Parameters.AddWithValue("$miktar", (double)miktar);
            kCmd.Parameters.AddWithValue("$bf", (double)birimFiyat);
            kCmd.Parameters.AddWithValue("$io", (double)iscilikOrani);
            kCmd.Parameters.AddWithValue("$it", (double)iscilik);
            kCmd.Parameters.AddWithValue("$ara", (double)ara);
            kCmd.Parameters.AddWithValue("$genel", (double)genel);
            kCmd.Parameters.AddWithValue("$aciklama", aciklama);
            kCmd.ExecuteNonQuery();
        }

        public List<AltinUrunu> TumAltinUrunleriniGetir()
        {
            var liste = new List<AltinUrunu>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM AltinTurleri ORDER BY Id ASC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                liste.Add(SatirdanUrunOku(r));
            }
            return liste;
        }

        public AltinUrunu AltinUrunuGetirKodla(string kod)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM AltinTurleri WHERE UPPER(Kod) = UPPER($kod) LIMIT 1;";
            cmd.Parameters.AddWithValue("$kod", kod ?? string.Empty);
            using var r = cmd.ExecuteReader();
            return r.Read() ? SatirdanUrunOku(r) : null;
        }

        private static AltinUrunu SatirdanUrunOku(SqliteDataReader r)
        {
            Enum.TryParse(r["Kategori"]?.ToString(), out AltinKategorisi kategori);
            AltinUrunu urun = AltinUrunFabrikasi.Olustur(kategori);
            urun.Id = Convert.ToInt32(r["Id"]);
            urun.Kod = r["Kod"]?.ToString() ?? string.Empty;
            urun.Ad = r["Ad"]?.ToString() ?? string.Empty;
            urun.Ayar = Convert.ToInt32(r["Ayar"]);
            urun.Birim = r["Birim"]?.ToString() ?? "Gram";
            urun.AlisFiyati = Convert.ToDecimal(r["AlisFiyati"]);
            urun.SatisFiyati = Convert.ToDecimal(r["SatisFiyati"]);
            urun.OncekiSatisFiyati = Convert.ToDecimal(r["OncekiSatisFiyati"]);
            urun.StokMiktari = Convert.ToDecimal(r["StokMiktari"]);
            urun.KritikStokEsigi = Convert.ToDecimal(r["KritikStokEsigi"]);
            urun.VarsayilanIscilikOrani = Convert.ToDecimal(r["VarsayilanIscilikOrani"]);
            urun.GuncellemeZamani = DateTime.TryParse(r["GuncellemeZamani"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt)
                ? dt : DateTime.Now;
            urun.Kaynak = r["Kaynak"]?.ToString() ?? "Veritabanı";
            return urun;
        }

        public void AltinKurlariniGuncelleVeGecmiseYaz(IEnumerable<AltinUrunu> urunler, string kaynak)
        {
            using var conn = BaglantiAc();
            using var tx = conn.BeginTransaction();
            DateTime simdi = DateTime.Now;

            foreach (var u in urunler)
            {
                // İlk canlı API senkronizasyonunda başlangıç arşiv verisini canlı kur bandına kalibre et
                using (var sonArsivCmd = conn.CreateCommand())
                {
                    sonArsivCmd.Transaction = tx;
                    sonArsivCmd.CommandText = "SELECT SatisFiyati FROM KurGecmisi WHERE AltinKodu = $kod AND Kaynak = 'Piyasa Arşivi' ORDER BY KayitZamani DESC LIMIT 1;";
                    sonArsivCmd.Parameters.AddWithValue("$kod", u.Kod);
                    object raw = sonArsivCmd.ExecuteScalar();
                    if (raw != null && raw != DBNull.Value)
                    {
                        decimal arsivSon = Convert.ToDecimal(raw);
                        if (arsivSon > 0 && Math.Abs(u.SatisFiyati - arsivSon) / arsivSon > 0.08m)
                        {
                            double oran = (double)(u.SatisFiyati / arsivSon);
                            using var kalibreCmd = conn.CreateCommand();
                            kalibreCmd.Transaction = tx;
                            kalibreCmd.CommandText = "UPDATE KurGecmisi SET SatisFiyati = ROUND(SatisFiyati * $oran, 2), AlisFiyati = ROUND(AlisFiyati * $oran, 2) WHERE AltinKodu = $kod AND Kaynak = 'Piyasa Arşivi';";
                            kalibreCmd.Parameters.AddWithValue("$oran", oran);
                            kalibreCmd.Parameters.AddWithValue("$kod", u.Kod);
                            kalibreCmd.ExecuteNonQuery();
                        }
                    }
                }

                using var upd = conn.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = @"
UPDATE AltinTurleri
SET OncekiSatisFiyati = CASE WHEN ABS(SatisFiyati - $satis) > 0.01 THEN SatisFiyati ELSE OncekiSatisFiyati END,
    AlisFiyati = $alis,
    SatisFiyati = $satis,
    GuncellemeZamani = $zaman,
    Kaynak = $kaynak
WHERE Kod = $kod;";
                upd.Parameters.AddWithValue("$alis", (double)u.AlisFiyati);
                upd.Parameters.AddWithValue("$satis", (double)u.SatisFiyati);
                upd.Parameters.AddWithValue("$zaman", simdi.ToString("O"));
                upd.Parameters.AddWithValue("$kaynak", kaynak);
                upd.Parameters.AddWithValue("$kod", u.Kod);
                upd.ExecuteNonQuery();

                using var hist = conn.CreateCommand();
                hist.Transaction = tx;
                hist.CommandText = @"
INSERT INTO KurGecmisi (AltinKodu, AltinAdi, AlisFiyati, SatisFiyati, KayitZamani, Kaynak)
VALUES ($kod, $ad, $alis, $satis, $zaman, $kaynak);";
                hist.Parameters.AddWithValue("$kod", u.Kod);
                hist.Parameters.AddWithValue("$ad", u.Ad);
                hist.Parameters.AddWithValue("$alis", (double)u.AlisFiyati);
                hist.Parameters.AddWithValue("$satis", (double)u.SatisFiyati);
                hist.Parameters.AddWithValue("$zaman", simdi.ToString("O"));
                hist.Parameters.AddWithValue("$kaynak", kaynak);
                hist.ExecuteNonQuery();
            }

            tx.Commit();
        }

        public void AltinUrunuKaydetVeyaGuncelle(AltinUrunu urun)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            if (urun.Id > 0)
            {
                cmd.CommandText = @"
UPDATE AltinTurleri
SET Ad = $ad, Kategori = $kat, Ayar = $ayar, Birim = $birim,
    AlisFiyati = $alis, SatisFiyati = $satis, StokMiktari = $stok,
    KritikStokEsigi = $kritik, VarsayilanIscilikOrani = $iscilik,
    GuncellemeZamani = $zaman, Kaynak = $kaynak
WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", urun.Id);
            }
            else
            {
                cmd.CommandText = @"
INSERT INTO AltinTurleri
(Kod, Ad, Kategori, Ayar, Birim, AlisFiyati, SatisFiyati, OncekiSatisFiyati, StokMiktari, KritikStokEsigi, VarsayilanIscilikOrani, GuncellemeZamani, Kaynak)
VALUES ($kod, $ad, $kat, $ayar, $birim, $alis, $satis, $satis, $stok, $kritik, $iscilik, $zaman, $kaynak);";
                cmd.Parameters.AddWithValue("$kod", urun.Kod.Trim().ToUpperInvariant());
            }

            cmd.Parameters.AddWithValue("$ad", urun.Ad.Trim());
            cmd.Parameters.AddWithValue("$kat", urun.Kategori.ToString());
            cmd.Parameters.AddWithValue("$ayar", urun.Ayar);
            cmd.Parameters.AddWithValue("$birim", urun.Birim);
            cmd.Parameters.AddWithValue("$alis", (double)urun.AlisFiyati);
            cmd.Parameters.AddWithValue("$satis", (double)urun.SatisFiyati);
            cmd.Parameters.AddWithValue("$stok", (double)urun.StokMiktari);
            cmd.Parameters.AddWithValue("$kritik", (double)urun.KritikStokEsigi);
            cmd.Parameters.AddWithValue("$iscilik", (double)urun.VarsayilanIscilikOrani);
            cmd.Parameters.AddWithValue("$zaman", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$kaynak", string.IsNullOrWhiteSpace(urun.Kaynak) ? "Manuel" : urun.Kaynak);
            cmd.ExecuteNonQuery();
        }

        public void StokGuncelle(int urunId, decimal yeniStok)
        {
            if (yeniStok < 0) throw new GecersizIslemException("Stok miktarı negatif olamaz.");
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE AltinTurleri SET StokMiktari = $stok WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$stok", (double)yeniStok);
            cmd.Parameters.AddWithValue("$id", urunId);
            cmd.ExecuteNonQuery();
        }

        public List<KurGecmisiKaydi> KurGecmisiniGetir(string altinKodu, int sonKayitSayisi = 30)
        {
            var liste = new List<KurGecmisiKaydi>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT * FROM (
    SELECT * FROM KurGecmisi
    WHERE AltinKodu = $kod
    ORDER BY KayitZamani DESC
    LIMIT $limit
) ORDER BY KayitZamani ASC;";
            cmd.Parameters.AddWithValue("$kod", altinKodu);
            cmd.Parameters.AddWithValue("$limit", sonKayitSayisi);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                liste.Add(new KurGecmisiKaydi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    AltinKodu = r["AltinKodu"].ToString(),
                    AltinAdi = r["AltinAdi"].ToString(),
                    AlisFiyati = Convert.ToDecimal(r["AlisFiyati"]),
                    SatisFiyati = Convert.ToDecimal(r["SatisFiyati"]),
                    KayitZamani = DateTime.TryParse(r["KayitZamani"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.Now,
                    Kaynak = r["Kaynak"]?.ToString() ?? ""
                });
            }
            return liste;
        }

        public List<Musteri> MusterileriGetir()
        {
            var liste = new List<Musteri>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT m.*, COALESCE(SUM(s.GenelToplam), 0) AS ToplamHacim
FROM Musteriler m
LEFT JOIN Satislar s ON s.MusteriId = m.Id
GROUP BY m.Id
ORDER BY m.Id ASC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                liste.Add(new Musteri
                {
                    Id = Convert.ToInt32(r["Id"]),
                    AdSoyad = r["AdSoyad"]?.ToString() ?? "",
                    Telefon = r["Telefon"]?.ToString() ?? "",
                    TcVergiNo = r["TcVergiNo"]?.ToString() ?? "",
                    Eposta = r["Eposta"]?.ToString() ?? "",
                    Notlar = r["Notlar"]?.ToString() ?? "",
                    KayitTarihi = DateTime.TryParse(r["KayitTarihi"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.Now,
                    ToplamIslemHacmi = Convert.ToDecimal(r["ToplamHacim"])
                });
            }
            return liste;
        }

        public int MusteriEkle(Musteri musteri)
        {
            if (string.IsNullOrWhiteSpace(musteri.AdSoyad))
                throw new GecersizIslemException("Müşteri adı soyadı boş bırakılamaz.");

            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
INSERT INTO Musteriler (AdSoyad, Telefon, TcVergiNo, Eposta, Notlar, KayitTarihi)
VALUES ($ad, $tel, $tc, $mail, $not, $tarih);
SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$ad", musteri.AdSoyad.Trim());
            cmd.Parameters.AddWithValue("$tel", musteri.Telefon?.Trim() ?? "");
            cmd.Parameters.AddWithValue("$tc", musteri.TcVergiNo?.Trim() ?? "");
            cmd.Parameters.AddWithValue("$mail", musteri.Eposta?.Trim() ?? "");
            cmd.Parameters.AddWithValue("$not", musteri.Notlar?.Trim() ?? "");
            cmd.Parameters.AddWithValue("$tarih", DateTime.Now.ToString("O"));
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public Satis SatisKaydet(Satis satis)
        {
            if (satis == null || satis.Kalemler.Count == 0)
                throw new GecersizIslemException("Fiş kesmek için sepete en az bir altın kalemi eklemelisiniz.");

            satis.ToplamlariYenidenHesapla();
            satis.Tarih = DateTime.Now;

            using var conn = BaglantiAc();
            using var tx = conn.BeginTransaction();

            // Çakışma imkânsız benzersiz fiş numarası üret (MAX + 1)
            using (var seqCmd = conn.CreateCommand())
            {
                seqCmd.Transaction = tx;
                string onEk = $"KKL-{satis.Tarih:yyyyMMdd}-";
                seqCmd.CommandText = "SELECT COALESCE(MAX(CAST(substr(FisNo, length($onek) + 1) AS INTEGER)), 0) FROM Satislar WHERE FisNo LIKE $desen;";
                seqCmd.Parameters.AddWithValue("$onek", onEk);
                seqCmd.Parameters.AddWithValue("$desen", onEk + "%");
                long gunSirasi = Convert.ToInt64(seqCmd.ExecuteScalar()) + 1;
                satis.FisNo = $"{onEk}{gunSirasi:D4}";
            }

            // Geçerli müşteri FK kontrolü (her koşulda güvenli)
            using (var musKontrol = conn.CreateCommand())
            {
                musKontrol.Transaction = tx;
                musKontrol.CommandText = "SELECT COUNT(*) FROM Musteriler WHERE Id = $mid;";
                musKontrol.Parameters.AddWithValue("$mid", satis.MusteriId);
                if (Convert.ToInt64(musKontrol.ExecuteScalar()) == 0)
                {
                    using var ilkMus = conn.CreateCommand();
                    ilkMus.Transaction = tx;
                    ilkMus.CommandText = "SELECT Id FROM Musteriler ORDER BY Id ASC LIMIT 1;";
                    satis.MusteriId = Convert.ToInt32(ilkMus.ExecuteScalar());
                }
            }

            // Stok kontrolü ve güncellemesi
            foreach (var kalem in satis.Kalemler)
            {
                using var stokSor = conn.CreateCommand();
                stokSor.Transaction = tx;
                stokSor.CommandText = "SELECT StokMiktari, Ad FROM AltinTurleri WHERE Id = $id;";
                stokSor.Parameters.AddWithValue("$id", kalem.AltinUrunuId);
                using var sr = stokSor.ExecuteReader();
                if (!sr.Read())
                    throw new GecersizIslemException($"Ürün bulunamadı: {kalem.AltinAdi}");

                decimal mevcutStok = Convert.ToDecimal(sr["StokMiktari"]);
                string ad = sr["Ad"].ToString();
                sr.Close();

                if (satis.IslemTuru == IslemTuru.Satis && mevcutStok < kalem.Miktar)
                    throw new YetersizStokException(ad, kalem.Miktar, mevcutStok);

                decimal yeniStok = satis.IslemTuru == IslemTuru.Satis
                    ? mevcutStok - kalem.Miktar
                    : mevcutStok + kalem.Miktar;

                using var stokGuncelle = conn.CreateCommand();
                stokGuncelle.Transaction = tx;
                stokGuncelle.CommandText = "UPDATE AltinTurleri SET StokMiktari = $stok WHERE Id = $id;";
                stokGuncelle.Parameters.AddWithValue("$stok", (double)Math.Round(yeniStok, 3));
                stokGuncelle.Parameters.AddWithValue("$id", kalem.AltinUrunuId);
                stokGuncelle.ExecuteNonQuery();
            }

            // Satış başlığı
            using (var insSatis = conn.CreateCommand())
            {
                insSatis.Transaction = tx;
                insSatis.CommandText = @"
INSERT INTO Satislar (FisNo, Tarih, MusteriId, MusteriAdi, IslemTuru, OdemeYontemi, AraToplam, ToplamIscilik, IndirimTutari, GenelToplam, KasiyerAdi, Aciklama)
VALUES ($fis, $tarih, $mid, $mad, $tur, $odeme, $ara, $isc, $ind, $genel, $kasiyer, $aciklama);
SELECT last_insert_rowid();";
                insSatis.Parameters.AddWithValue("$fis", satis.FisNo);
                insSatis.Parameters.AddWithValue("$tarih", satis.Tarih.ToString("O"));
                insSatis.Parameters.AddWithValue("$mid", satis.MusteriId <= 0 ? 1 : satis.MusteriId);
                insSatis.Parameters.AddWithValue("$mad", satis.MusteriAdi);
                insSatis.Parameters.AddWithValue("$tur", satis.IslemTuru.ToString());
                insSatis.Parameters.AddWithValue("$odeme", satis.OdemeYontemi.ToString());
                insSatis.Parameters.AddWithValue("$ara", (double)satis.AraToplam);
                insSatis.Parameters.AddWithValue("$isc", (double)satis.ToplamIscilik);
                insSatis.Parameters.AddWithValue("$ind", (double)satis.IndirimTutari);
                insSatis.Parameters.AddWithValue("$genel", (double)satis.GenelToplam);
                insSatis.Parameters.AddWithValue("$kasiyer", satis.KasiyerAdi);
                insSatis.Parameters.AddWithValue("$aciklama", satis.Aciklama ?? "");
                satis.Id = Convert.ToInt32(insSatis.ExecuteScalar());
            }

            // Satış kalemleri
            foreach (var k in satis.Kalemler)
            {
                k.SatisId = satis.Id;
                using var insKalem = conn.CreateCommand();
                insKalem.Transaction = tx;
                insKalem.CommandText = @"
INSERT INTO SatisKalemleri (SatisId, AltinUrunuId, AltinKodu, AltinAdi, Ayar, Birim, Miktar, BirimFiyat, IscilikOrani, IscilikTutari, AraToplam, GenelTutar, Aciklama)
VALUES ($sid, $uid, $kod, $ad, $ayar, $birim, $miktar, $bf, $io, $it, $ara, $genel, $aciklama);";
                insKalem.Parameters.AddWithValue("$sid", satis.Id);
                insKalem.Parameters.AddWithValue("$uid", k.AltinUrunuId);
                insKalem.Parameters.AddWithValue("$kod", k.AltinKodu);
                insKalem.Parameters.AddWithValue("$ad", k.AltinAdi);
                insKalem.Parameters.AddWithValue("$ayar", k.Ayar);
                insKalem.Parameters.AddWithValue("$birim", k.Birim);
                insKalem.Parameters.AddWithValue("$miktar", (double)k.Miktar);
                insKalem.Parameters.AddWithValue("$bf", (double)k.BirimFiyat);
                insKalem.Parameters.AddWithValue("$io", (double)k.IscilikOrani);
                insKalem.Parameters.AddWithValue("$it", (double)k.IscilikTutari);
                insKalem.Parameters.AddWithValue("$ara", (double)k.AraToplam);
                insKalem.Parameters.AddWithValue("$genel", (double)k.GenelTutar);
                insKalem.Parameters.AddWithValue("$aciklama", k.Aciklama ?? "");
                insKalem.ExecuteNonQuery();
            }

            tx.Commit();
            return satis;
        }

        public List<Satis> SatislariGetir(int sonKayitSayisi = 100)
        {
            var liste = new List<Satis>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT s.*, COALESCE(m.Telefon, '') AS MusteriTel
FROM Satislar s
LEFT JOIN Musteriler m ON m.Id = s.MusteriId
ORDER BY s.Tarih DESC
LIMIT $limit;";
            cmd.Parameters.AddWithValue("$limit", sonKayitSayisi);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Enum.TryParse(r["IslemTuru"]?.ToString(), out IslemTuru tur);
                Enum.TryParse(r["OdemeYontemi"]?.ToString(), out OdemeYontemi odeme);
                liste.Add(new Satis
                {
                    Id = Convert.ToInt32(r["Id"]),
                    FisNo = r["FisNo"]?.ToString() ?? "",
                    Tarih = DateTime.TryParse(r["Tarih"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.Now,
                    MusteriId = Convert.ToInt32(r["MusteriId"]),
                    MusteriAdi = r["MusteriAdi"]?.ToString() ?? "",
                    MusteriTelefon = r["MusteriTel"]?.ToString() ?? "",
                    IslemTuru = tur,
                    OdemeYontemi = odeme,
                    AraToplam = Convert.ToDecimal(r["AraToplam"]),
                    ToplamIscilik = Convert.ToDecimal(r["ToplamIscilik"]),
                    IndirimTutari = Convert.ToDecimal(r["IndirimTutari"]),
                    GenelToplam = Convert.ToDecimal(r["GenelToplam"]),
                    KasiyerAdi = r["KasiyerAdi"]?.ToString() ?? "",
                    Aciklama = r["Aciklama"]?.ToString() ?? ""
                });
            }
            return liste;
        }

        public Satis SatisDetayGetir(int satisId)
        {
            var satis = SatislariGetir(500).FirstOrDefault(s => s.Id == satisId);
            if (satis == null) return null;

            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM SatisKalemleri WHERE SatisId = $sid ORDER BY Id ASC;";
            cmd.Parameters.AddWithValue("$sid", satisId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                satis.Kalemler.Add(new SatisKalemi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    SatisId = satisId,
                    AltinUrunuId = Convert.ToInt32(r["AltinUrunuId"]),
                    AltinKodu = r["AltinKodu"]?.ToString() ?? "",
                    AltinAdi = r["AltinAdi"]?.ToString() ?? "",
                    Ayar = Convert.ToInt32(r["Ayar"]),
                    Birim = r["Birim"]?.ToString() ?? "",
                    Miktar = Convert.ToDecimal(r["Miktar"]),
                    BirimFiyat = Convert.ToDecimal(r["BirimFiyat"]),
                    IscilikOrani = Convert.ToDecimal(r["IscilikOrani"]),
                    IscilikTutari = Convert.ToDecimal(r["IscilikTutari"]),
                    AraToplam = Convert.ToDecimal(r["AraToplam"]),
                    GenelTutar = Convert.ToDecimal(r["GenelTutar"]),
                    Aciklama = r["Aciklama"]?.ToString() ?? ""
                });
            }
            return satis;
        }

        public GunlukOzetDto GunlukOzetGetir()
        {
            var ozet = new GunlukOzetDto();
            string bugun = DateTime.Now.ToString("yyyy-MM-dd");

            using var conn = BaglantiAc();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
SELECT
    COUNT(*) AS Adet,
    COALESCE(SUM(CASE WHEN IslemTuru = 'Satis' THEN GenelToplam ELSE 0 END), 0) AS SatisCiro,
    COALESCE(SUM(CASE WHEN IslemTuru = 'Bozdurma' THEN GenelToplam ELSE 0 END), 0) AS BozdurmaCiro,
    COALESCE(SUM(CASE WHEN IslemTuru = 'Satis' THEN ToplamIscilik + (AraToplam * 0.018) ELSE 0 END), 0) AS TahminiKar
FROM Satislar
WHERE substr(Tarih, 1, 10) = $bugun;";
                cmd.Parameters.AddWithValue("$bugun", bugun);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    ozet.BugunkuIslemSayisi = Convert.ToInt32(r["Adet"]);
                    ozet.BugunkuSatisCirosu = Math.Round(Convert.ToDecimal(r["SatisCiro"]), 2);
                    ozet.BugunkuBozdurmaTutari = Math.Round(Convert.ToDecimal(r["BozdurmaCiro"]), 2);
                    ozet.TahminiKar = Math.Round(Convert.ToDecimal(r["TahminiKar"]), 2);
                }
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
SELECT
    COALESCE(SUM(StokMiktari * AlisFiyati), 0) AS StokDeger,
    SUM(CASE WHEN StokMiktari <= KritikStokEsigi THEN 1 ELSE 0 END) AS KritikSayi
FROM AltinTurleri;";
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    ozet.ToplamStokDegeri = Math.Round(Convert.ToDecimal(r["StokDeger"]), 2);
                    ozet.KritikStokSayisi = Convert.ToInt32(r["KritikSayi"] == DBNull.Value ? 0 : r["KritikSayi"]);
                }
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
SELECT sk.AltinAdi, SUM(sk.GenelTutar) AS Tutar
FROM SatisKalemleri sk
JOIN Satislar s ON s.Id = sk.SatisId
WHERE s.IslemTuru = 'Satis'
GROUP BY sk.AltinAdi
ORDER BY Tutar DESC
LIMIT 1;";
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    ozet.EnCokSatanAltin = r["AltinAdi"]?.ToString() ?? "-";
                }
            }

            return ozet;
        }

        public List<SatisDagilimDto> SatisDagiliminiGetir()
        {
            var liste = new List<SatisDagilimDto>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT sk.AltinAdi, SUM(sk.GenelTutar) AS Tutar, SUM(sk.Miktar) AS Miktar
FROM SatisKalemleri sk
JOIN Satislar s ON s.Id = sk.SatisId
WHERE s.IslemTuru = 'Satis'
GROUP BY sk.AltinAdi
ORDER BY Tutar DESC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                liste.Add(new SatisDagilimDto
                {
                    AltinAdi = r["AltinAdi"]?.ToString() ?? "",
                    ToplamTutar = Math.Round(Convert.ToDecimal(r["Tutar"]), 2),
                    ToplamMiktar = Math.Round(Convert.ToDecimal(r["Miktar"]), 2)
                });
            }
            return liste;
        }

        public AiAyarlari AyarlariGetir()
        {
            var ayar = new AiAyarlari();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Anahtar, Deger FROM SistemAyarlari;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string k = r["Anahtar"]?.ToString() ?? "";
                string v = r["Deger"]?.ToString() ?? "";
                switch (k)
                {
                    case "AiSaglayici":
                        if (Enum.TryParse(v, out AiSaglayiciTuru tur)) ayar.Saglayici = tur;
                        break;
                    case "AiApiKey": ayar.ApiAnahtari = v; break;
                    case "AiModel": if (!string.IsNullOrWhiteSpace(v)) ayar.ModelAdi = v; break;
                    case "AiEndpoint": if (!string.IsNullOrWhiteSpace(v)) ayar.EndpointUrl = v; break;
                    case "MagazaAdi": if (!string.IsNullOrWhiteSpace(v)) ayar.MagazaAdi = v; break;
                    case "MagazaAdres": if (!string.IsNullOrWhiteSpace(v)) ayar.MagazaAdres = v; break;
                    case "MagazaTelefon": if (!string.IsNullOrWhiteSpace(v)) ayar.MagazaTelefon = v; break;
                    case "VergiDairesiNo": if (!string.IsNullOrWhiteSpace(v)) ayar.VergiDairesiNo = v; break;
                }
            }
            return ayar;
        }

        public void AyarlariKaydet(AiAyarlari ayarlar)
        {
            using var conn = BaglantiAc();
            using var tx = conn.BeginTransaction();
            var ciftler = new Dictionary<string, string>
            {
                ["AiSaglayici"] = ayarlar.Saglayici.ToString(),
                ["AiApiKey"] = ayarlar.ApiAnahtari ?? "",
                ["AiModel"] = ayarlar.ModelAdi ?? "gemini-2.5-flash",
                ["AiEndpoint"] = ayarlar.EndpointUrl ?? "",
                ["MagazaAdi"] = ayarlar.MagazaAdi ?? "KEKLİK KUYUMCULUK — Zihni Keklik",
                ["MagazaAdres"] = ayarlar.MagazaAdres ?? "",
                ["MagazaTelefon"] = ayarlar.MagazaTelefon ?? "",
                ["VergiDairesiNo"] = ayarlar.VergiDairesiNo ?? ""
            };

            foreach (var kv in ciftler)
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT OR REPLACE INTO SistemAyarlari (Anahtar, Deger) VALUES ($k, $v);";
                cmd.Parameters.AddWithValue("$k", kv.Key);
                cmd.Parameters.AddWithValue("$v", kv.Value);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
        }

        private static string Sha256Hash(string metin)
        {
            byte[] bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(metin ?? ""));
            return Convert.ToHexString(bytes);
        }

        private void KullaniciVeEmanetBaslangicEkle(SqliteConnection conn)
        {
            using (var kKontrol = conn.CreateCommand())
            {
                kKontrol.CommandText = "SELECT COUNT(*) FROM Kullanicilar;";
                if (Convert.ToInt64(kKontrol.ExecuteScalar()) == 0)
                {
                    using var ins = conn.CreateCommand();
                    ins.CommandText = @"
INSERT INTO Kullanicilar (KullaniciAdi, AdSoyad, Rol, SifreHash, Aktif) VALUES
('admin', 'Kaan Mert KEKLİK', 'Yönetici', $h1, 1),
('zihni', 'Zihni Keklik', 'Mağaza Sahibi', $h2, 1),
('kasiyer', 'Elif Kasiyer', 'Kasiyer', $h3, 1);";
                    string h = Sha256Hash("1234");
                    ins.Parameters.AddWithValue("$h1", h);
                    ins.Parameters.AddWithValue("$h2", h);
                    ins.Parameters.AddWithValue("$h3", h);
                    ins.ExecuteNonQuery();
                }
            }

            using (var eKontrol = conn.CreateCommand())
            {
                eKontrol.CommandText = "SELECT COUNT(*) FROM EmanetKayitlari;";
                if (Convert.ToInt64(eKontrol.ExecuteScalar()) == 0)
                {
                    DateTime simdi = DateTime.Now;
                    using var ins = conn.CreateCommand();
                    ins.CommandText = @"
INSERT INTO EmanetKayitlari (MusteriId, MusteriAdi, AltinKodu, AltinAdi, Miktar, Birim, Tur, KayitTarihi, TeslimEdildi, Aciklama) VALUES
(2, 'Ahmet Yılmaz', 'CEYREK', 'Çeyrek Altın', 6, 'Adet', 'MusteriEmaneti', $t1, 0, 'Düğün sonrası kasada emanet'),
(3, 'Zeynep Karahan', 'BILEZIK22', '22 Ayar Bilezik', 24.5, 'Gram', 'MusteriEmaneti', $t2, 0, '2 adet burma bilezik bakım/emanet'),
(4, 'Mehmet Demir', 'GRAM', 'Gram Altın (24K)', 5, 'Gram', 'VeresiyeAlacak', $t3, 0, 'Ay sonu has kapama sözlü cari');";
                    ins.Parameters.AddWithValue("$t1", simdi.AddDays(-3).ToString("O"));
                    ins.Parameters.AddWithValue("$t2", simdi.AddDays(-1).ToString("O"));
                    ins.Parameters.AddWithValue("$t3", simdi.AddHours(-5).ToString("O"));
                    ins.ExecuteNonQuery();
                }
            }

            using (var lKontrol = conn.CreateCommand())
            {
                lKontrol.CommandText = "SELECT COUNT(*) FROM IslemLoglari;";
                if (Convert.ToInt64(lKontrol.ExecuteScalar()) == 0)
                {
                    DateTime simdi = DateTime.Now;
                    using var ins = conn.CreateCommand();
                    ins.CommandText = @"
INSERT INTO IslemLoglari (Tarih, KullaniciAdi, Rol, IslemTuru, Detay) VALUES
($t1, 'Zihni Keklik', 'Mağaza Sahibi', 'SİSTEM', 'Keklik Kuyumculuk AI otomasyonu ve SQLite veritabanı başlatıldı.'),
($t2, 'Kaan Mert KEKLİK', 'Yönetici', 'KUR SENKRON', 'Canlı Kapalıçarşı & 7/24 Spot kur akışı senkronize edildi.');";
                    ins.Parameters.AddWithValue("$t1", simdi.AddMinutes(-35).ToString("O"));
                    ins.Parameters.AddWithValue("$t2", simdi.AddMinutes(-12).ToString("O"));
                    ins.ExecuteNonQuery();
                }
            }

            using (var aKontrol = conn.CreateCommand())
            {
                aKontrol.CommandText = "SELECT COUNT(*) FROM KurAlarmlari;";
                if (Convert.ToInt64(aKontrol.ExecuteScalar()) == 0)
                {
                    using var ins = conn.CreateCommand();
                    ins.CommandText = @"
INSERT INTO KurAlarmlari (AltinKodu, AltinAdi, Yon, HedefFiyat, Aktif, OlusturmaTarihi, Notlar) VALUES
('GRAM', 'Gram Altın (24K)', 'UstuneCikinca', 6100.00, 1, $t1, 'Toptan has alım eşiği'),
('CEYREK', 'Çeyrek Altın', 'AltinaDusunce', 9200.00, 1, $t1, 'Düğün sezonu stok alım fırsatı');";
                    ins.Parameters.AddWithValue("$t1", DateTime.Now.ToString("O"));
                    ins.ExecuteNonQuery();
                }
            }
        }

        public Kullanici GirisDogrula(string kullaniciAdi, string sifre)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, KullaniciAdi, AdSoyad, Rol, Aktif FROM Kullanicilar WHERE LOWER(KullaniciAdi) = LOWER($k) AND SifreHash = $h AND Aktif = 1 LIMIT 1;";
            cmd.Parameters.AddWithValue("$k", (kullaniciAdi ?? "").Trim());
            cmd.Parameters.AddWithValue("$h", Sha256Hash(sifre ?? ""));
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Kullanici
            {
                Id = Convert.ToInt32(r["Id"]),
                KullaniciAdi = r["KullaniciAdi"].ToString(),
                AdSoyad = r["AdSoyad"].ToString(),
                Rol = r["Rol"].ToString(),
                Aktif = Convert.ToInt32(r["Aktif"]) == 1
            };
        }

        public List<EmanetKaydi> EmanetleriGetir()
        {
            var urunMap = TumAltinUrunleriniGetir().ToDictionary(u => u.Kod, u => u, StringComparer.OrdinalIgnoreCase);
            var liste = new List<EmanetKaydi>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM EmanetKayitlari ORDER BY TeslimEdildi ASC, KayitTarihi DESC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Enum.TryParse(r["Tur"]?.ToString(), out EmanetTuru tur);
                string kod = r["AltinKodu"]?.ToString() ?? "GRAM";
                decimal miktar = Convert.ToDecimal(r["Miktar"]);
                decimal canliTl = urunMap.TryGetValue(kod, out var u) ? Math.Round(miktar * u.SatisFiyati, 2) : 0m;

                liste.Add(new EmanetKaydi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    MusteriId = Convert.ToInt32(r["MusteriId"]),
                    MusteriAdi = r["MusteriAdi"]?.ToString() ?? "",
                    AltinKodu = kod,
                    AltinAdi = r["AltinAdi"]?.ToString() ?? "",
                    Miktar = miktar,
                    Birim = r["Birim"]?.ToString() ?? "Gram",
                    Tur = tur,
                    KayitTarihi = DateTime.TryParse(r["KayitTarihi"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.Now,
                    TeslimEdildi = Convert.ToInt32(r["TeslimEdildi"]) == 1,
                    Aciklama = r["Aciklama"]?.ToString() ?? "",
                    CanliTlDegeri = canliTl
                });
            }
            return liste;
        }

        public int EmanetEkle(EmanetKaydi kayit)
        {
            if (kayit.Miktar <= 0) throw new GecersizIslemException("Emanet miktarı sıfırdan büyük olmalıdır.");
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
INSERT INTO EmanetKayitlari (MusteriId, MusteriAdi, AltinKodu, AltinAdi, Miktar, Birim, Tur, KayitTarihi, TeslimEdildi, Aciklama)
VALUES ($mid, $mad, $kod, $ad, $mik, $birim, $tur, $tar, 0, $acik);
SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$mid", kayit.MusteriId <= 0 ? 1 : kayit.MusteriId);
            cmd.Parameters.AddWithValue("$mad", kayit.MusteriAdi);
            cmd.Parameters.AddWithValue("$kod", kayit.AltinKodu);
            cmd.Parameters.AddWithValue("$ad", kayit.AltinAdi);
            cmd.Parameters.AddWithValue("$mik", (double)kayit.Miktar);
            cmd.Parameters.AddWithValue("$birim", kayit.Birim);
            cmd.Parameters.AddWithValue("$tur", kayit.Tur.ToString());
            cmd.Parameters.AddWithValue("$tar", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$acik", kayit.Aciklama ?? "");
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void EmanetTeslimEt(int emanetId)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE EmanetKayitlari SET TeslimEdildi = 1 WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", emanetId);
            cmd.ExecuteNonQuery();
        }

        public void LogEkle(string kullaniciAdi, string rol, string islemTuru, string detay)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
INSERT INTO IslemLoglari (Tarih, KullaniciAdi, Rol, IslemTuru, Detay)
VALUES ($t, $k, $r, $tur, $detay);";
            cmd.Parameters.AddWithValue("$t", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$k", string.IsNullOrWhiteSpace(kullaniciAdi) ? "Sistem" : kullaniciAdi.Trim());
            cmd.Parameters.AddWithValue("$r", string.IsNullOrWhiteSpace(rol) ? "Sistem" : rol.Trim());
            cmd.Parameters.AddWithValue("$tur", string.IsNullOrWhiteSpace(islemTuru) ? "GENEL" : islemTuru.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("$detay", detay ?? "");
            cmd.ExecuteNonQuery();
        }

        public List<IslemLogu> LoglariGetir(int sonKayitSayisi = 250)
        {
            var liste = new List<IslemLogu>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM IslemLoglari ORDER BY Id DESC LIMIT $limit;";
            cmd.Parameters.AddWithValue("$limit", sonKayitSayisi);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                liste.Add(new IslemLogu
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Tarih = DateTime.TryParse(r["Tarih"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.Now,
                    KullaniciAdi = r["KullaniciAdi"]?.ToString() ?? "",
                    Rol = r["Rol"]?.ToString() ?? "",
                    IslemTuru = r["IslemTuru"]?.ToString() ?? "",
                    Detay = r["Detay"]?.ToString() ?? ""
                });
            }
            return liste;
        }

        public string VeritabaniYedekle(string hedefDosyaYolu)
        {
            if (string.IsNullOrWhiteSpace(hedefDosyaYolu))
                throw new GecersizIslemException("Geçerli bir yedek dosya yolu seçilmelidir.");

            string klasor = Path.GetDirectoryName(hedefDosyaYolu);
            if (!string.IsNullOrWhiteSpace(klasor))
                Directory.CreateDirectory(klasor);

            // SQLite Online Backup API: Veritabanı çalışırken kilit hatası olmadan tutarlı sıcak yedek alır.
            using var kaynak = BaglantiAc();
            using var hedef = new SqliteConnection($"Data Source={hedefDosyaYolu};Pooling=False");
            hedef.Open();
            kaynak.BackupDatabase(hedef);
            return hedefDosyaYolu;
        }

        public List<KurAlarmi> KurAlarmlariniGetir()
        {
            var liste = new List<KurAlarmi>();
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM KurAlarmlari ORDER BY Aktif DESC, Id DESC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Enum.TryParse(r["Yon"]?.ToString(), out AlarmYonu yon);
                DateTime? tetik = DateTime.TryParse(r["TetiklenmeTarihi"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var td) ? td : null;
                liste.Add(new KurAlarmi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    AltinKodu = r["AltinKodu"]?.ToString() ?? "GRAM",
                    AltinAdi = r["AltinAdi"]?.ToString() ?? "",
                    Yon = yon,
                    HedefFiyat = Convert.ToDecimal(r["HedefFiyat"]),
                    Aktif = Convert.ToInt32(r["Aktif"]) == 1,
                    OlusturmaTarihi = DateTime.TryParse(r["OlusturmaTarihi"]?.ToString(), null, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.Now,
                    TetiklenmeTarihi = tetik,
                    Not = r["Notlar"]?.ToString() ?? ""
                });
            }
            return liste;
        }

        public int KurAlarmiEkle(KurAlarmi alarm)
        {
            if (alarm == null || alarm.HedefFiyat <= 0)
                throw new GecersizIslemException("Alarm hedef fiyatı sıfırdan büyük olmalıdır.");

            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
INSERT INTO KurAlarmlari (AltinKodu, AltinAdi, Yon, HedefFiyat, Aktif, OlusturmaTarihi, Notlar)
VALUES ($kod, $ad, $yon, $fiyat, 1, $tar, $not);
SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$kod", alarm.AltinKodu);
            cmd.Parameters.AddWithValue("$ad", alarm.AltinAdi);
            cmd.Parameters.AddWithValue("$yon", alarm.Yon.ToString());
            cmd.Parameters.AddWithValue("$fiyat", (double)alarm.HedefFiyat);
            cmd.Parameters.AddWithValue("$tar", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$not", alarm.Not ?? "");
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void KurAlarmiSil(int alarmId)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM KurAlarmlari WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", alarmId);
            cmd.ExecuteNonQuery();
        }

        public void KurAlarmiTetiklendiIsaretle(int alarmId)
        {
            using var conn = BaglantiAc();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE KurAlarmlari SET Aktif = 0, TetiklenmeTarihi = $t WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$t", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$id", alarmId);
            cmd.ExecuteNonQuery();
        }
    }
}
