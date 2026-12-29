using System;
using System.Drawing;
using AureliaAI_Kuyumculuk.UI;

namespace AureliaAI_Kuyumculuk.Models
{
    public enum AltinKategorisi
    {
        Sarrafiye,
        GramVeHas,
        TakilikIscilikli
    }

    /// <summary>
    /// Tüm altın türlerinin soyut (abstract) temel sınıfı.
    /// Kalıtım (Inheritance), Kapsülleme (Encapsulation) ve Çok Biçimlilik (Polymorphism) uygular.
    /// </summary>
    public abstract class AltinUrunu
    {
        private decimal _alisFiyati;
        private decimal _satisFiyati;
        private decimal _stokMiktari;

        public int Id { get; set; }
        public string Kod { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public AltinKategorisi Kategori { get; protected set; }
        public int Ayar { get; set; }
        public string Birim { get; set; } = "Gram";

        public decimal AlisFiyati
        {
            get => _alisFiyati;
            set => _alisFiyati = value < 0 ? 0 : Math.Round(value, 2);
        }

        public decimal SatisFiyati
        {
            get => _satisFiyati;
            set => _satisFiyati = value < 0 ? 0 : Math.Round(value, 2);
        }

        public decimal OncekiSatisFiyati { get; set; }

        public decimal StokMiktari
        {
            get => _stokMiktari;
            set => _stokMiktari = value < 0 ? 0 : Math.Round(value, 3);
        }

        public decimal KritikStokEsigi { get; set; } = 10m;
        public decimal VarsayilanIscilikOrani { get; set; }
        public DateTime GuncellemeZamani { get; set; } = DateTime.Now;
        public string Kaynak { get; set; } = "Veritabanı";

        public decimal DegisimYuzdesi
        {
            get
            {
                if (OncekiSatisFiyati <= 0) return 0m;
                return Math.Round(((SatisFiyati - OncekiSatisFiyati) / OncekiSatisFiyati) * 100m, 2);
            }
        }

        public decimal Makas => Math.Round(SatisFiyati - AlisFiyati, 2);
        public decimal StokDegeri => Math.Round(StokMiktari * AlisFiyati, 2);
        public bool StokKritikMi => StokMiktari <= KritikStokEsigi;
        public decimal SonTikFarki { get; set; }
        public Image Gorsel => AltinGorselDeposu.AltinGorseliGetir(Kod, 48);
        public Image BuyukGorsel => AltinGorselDeposu.AltinGorseliGetir(Kod, 72);

        /// <summary>
        /// Gerçek kuyumculuk has/milyem karşılığı (1 birim ürünün 24K Has Altın gram eşdeğeri).
        /// </summary>
        public decimal HasAltinKatsayisi => (Kod ?? "").ToUpperInvariant() switch
        {
            "HAS" => 1.000m,
            "GRAM" => 0.995m,
            "BILEZIK22" => 0.916m,
            "TAKI18" => 0.750m,
            "TAKI14" => 0.585m,
            "CEYREK" => 1.607m,
            "YARIM" => 3.214m,
            "TAM" => 6.428m,
            "CUMHURIYET" => 6.615m,
            "RESAT" => 6.600m,
            _ => Ayar / 24m
        };

        public decimal StokHasGram => Math.Round(StokMiktari * HasAltinKatsayisi, 2);

        public string KategoriAdi => Kategori switch
        {
            AltinKategorisi.Sarrafiye => "Sarrafiye",
            AltinKategorisi.GramVeHas => "Gram / Has",
            AltinKategorisi.TakilikIscilikli => "İşçilikli Takı",
            _ => "Diğer"
        };

        public string StokDurumuMetni => StokKritikMi ? "KRİTİK STOK" : "Yeterli";

        /// <summary>
        /// Polimorfik satış tutarı hesabı — alt sınıflar kendi altın türüne göre ezer.
        /// </summary>
        public abstract decimal SatisTutariHesapla(decimal miktar, decimal iscilikYuzdesi);

        /// <summary>
        /// Polimorfik bozdurma (alış) tutarı hesabı.
        /// </summary>
        public abstract decimal AlisTutariHesapla(decimal miktar);

        /// <summary>
        /// Fiş ve kullanıcı bilgilendirmesi için hesaplama formülü özeti.
        /// </summary>
        public abstract string HesaplamaAciklamasi(decimal miktar, decimal iscilikYuzdesi);

        public decimal IscilikTutariHesapla(decimal miktar, decimal iscilikYuzdesi)
        {
            decimal baz = Math.Round(miktar * SatisFiyati, 2);
            decimal genel = SatisTutariHesapla(miktar, iscilikYuzdesi);
            return Math.Max(0m, Math.Round(genel - baz, 2));
        }

        public override string ToString() => $"{Ad} ({Ayar}K) - {SatisFiyati:N2} ₺";
    }

    /// <summary>
    /// Çeyrek, Yarım, Tam, Cumhuriyet ve Reşat gibi adet bazlı sarrafiye altın sınıfı.
    /// </summary>
    public sealed class SarrafiyeAltin : AltinUrunu
    {
        public SarrafiyeAltin()
        {
            Kategori = AltinKategorisi.Sarrafiye;
            Birim = "Adet";
        }

        public override decimal SatisTutariHesapla(decimal miktar, decimal iscilikYuzdesi)
        {
            if (miktar <= 0) throw new GecersizIslemException("Sarrafiye miktarı sıfırdan büyük olmalıdır.");
            decimal bazTutar = miktar * SatisFiyati;
            decimal ekUcret = bazTutar * (Math.Max(0m, iscilikYuzdesi) / 100m);
            return Math.Round(bazTutar + ekUcret, 2);
        }

        public override decimal AlisTutariHesapla(decimal miktar)
        {
            if (miktar <= 0) throw new GecersizIslemException("Bozdurma miktarı sıfırdan büyük olmalıdır.");
            return Math.Round(miktar * AlisFiyati, 2);
        }

        public override string HesaplamaAciklamasi(decimal miktar, decimal iscilikYuzdesi)
            => $"{miktar:N0} Adet × {SatisFiyati:N2} ₺" + (iscilikYuzdesi > 0 ? $" (+%{iscilikYuzdesi:N1} hizmet)" : " (işçiliksiz)");
    }

    /// <summary>
    /// 24 Ayar Has Altın ve Gram Altın sınıfı.
    /// </summary>
    public sealed class GramVeHasAltin : AltinUrunu
    {
        public GramVeHasAltin()
        {
            Kategori = AltinKategorisi.GramVeHas;
            Birim = "Gram";
        }

        public override decimal SatisTutariHesapla(decimal miktar, decimal iscilikYuzdesi)
        {
            if (miktar <= 0) throw new GecersizIslemException("Gram miktarı sıfırdan büyük olmalıdır.");
            decimal bazTutar = miktar * SatisFiyati;
            decimal ambalajIscilik = bazTutar * (Math.Max(0m, iscilikYuzdesi) / 100m);
            return Math.Round(bazTutar + ambalajIscilik, 2);
        }

        public override decimal AlisTutariHesapla(decimal miktar)
        {
            if (miktar <= 0) throw new GecersizIslemException("Bozdurma gramı sıfırdan büyük olmalıdır.");
            return Math.Round(miktar * AlisFiyati, 2);
        }

        public override string HesaplamaAciklamasi(decimal miktar, decimal iscilikYuzdesi)
            => $"{miktar:N2} gr × {SatisFiyati:N2} ₺" + (iscilikYuzdesi > 0 ? $" (+%{iscilikYuzdesi:N1} paket)" : "");
    }

    /// <summary>
    /// 22 Ayar Bilezik, 18 Ayar ve 14 Ayar işçilikli takı sınıfı.
    /// Satışta işçilik eklenir; bozdurmada işçilik hariç hurda/alış kuru uygulanır.
    /// </summary>
    public sealed class IscilikliTakiAltin : AltinUrunu
    {
        public IscilikliTakiAltin()
        {
            Kategori = AltinKategorisi.TakilikIscilikli;
            Birim = "Gram";
        }

        public override decimal SatisTutariHesapla(decimal miktar, decimal iscilikYuzdesi)
        {
            if (miktar <= 0) throw new GecersizIslemException("Takı gramı sıfırdan büyük olmalıdır.");
            decimal etkinIscilik = iscilikYuzdesi < 0 ? VarsayilanIscilikOrani : iscilikYuzdesi;
            decimal baz = miktar * SatisFiyati;
            decimal iscilik = baz * (etkinIscilik / 100m);
            return Math.Round(baz + iscilik, 2);
        }

        public override decimal AlisTutariHesapla(decimal miktar)
        {
            if (miktar <= 0) throw new GecersizIslemException("Bozdurma gramı sıfırdan büyük olmalıdır.");
            // Takı bozdurmada işçilik geri ödenmez, sadece gram alış fiyatı hesaplanır.
            return Math.Round(miktar * AlisFiyati, 2);
        }

        public override string HesaplamaAciklamasi(decimal miktar, decimal iscilikYuzdesi)
            => $"{miktar:N2} gr × {SatisFiyati:N2} ₺ + %{iscilikYuzdesi:N1} işçilik ({Ayar} Ayar)";
    }

    /// <summary>
    /// Factory Pattern: Kategoriye göre uygun AltinUrunu somut nesnesini üretir.
    /// </summary>
    public static class AltinUrunFabrikasi
    {
        public static AltinUrunu Olustur(AltinKategorisi kategori)
        {
            return kategori switch
            {
                AltinKategorisi.Sarrafiye => new SarrafiyeAltin(),
                AltinKategorisi.GramVeHas => new GramVeHasAltin(),
                AltinKategorisi.TakilikIscilikli => new IscilikliTakiAltin(),
                _ => new GramVeHasAltin()
            };
        }
    }
}
