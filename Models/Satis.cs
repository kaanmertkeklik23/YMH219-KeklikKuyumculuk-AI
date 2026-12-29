using System;
using System.Collections.Generic;
using System.Linq;

namespace AureliaAI_Kuyumculuk.Models
{
    public enum IslemTuru
    {
        Satis,
        Bozdurma
    }

    public enum OdemeYontemi
    {
        Nakit,
        KrediKarti,
        HavaleEft,
        Karisik
    }

    public sealed class SatisKalemi
    {
        public int Id { get; set; }
        public int SatisId { get; set; }
        public int AltinUrunuId { get; set; }
        public string AltinKodu { get; set; } = string.Empty;
        public string AltinAdi { get; set; } = string.Empty;
        public int Ayar { get; set; }
        public string Birim { get; set; } = "Gram";
        public decimal Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal IscilikOrani { get; set; }
        public decimal IscilikTutari { get; set; }
        public decimal AraToplam { get; set; }
        public decimal GenelTutar { get; set; }
        public string Aciklama { get; set; } = string.Empty;
    }

    public sealed class Satis
    {
        public int Id { get; set; }
        public string FisNo { get; set; } = string.Empty;
        public DateTime Tarih { get; set; } = DateTime.Now;
        public int MusteriId { get; set; }
        public string MusteriAdi { get; set; } = "Perakende Müşteri";
        public string MusteriTelefon { get; set; } = string.Empty;
        public IslemTuru IslemTuru { get; set; } = IslemTuru.Satis;
        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.Nakit;
        public decimal AraToplam { get; set; }
        public decimal ToplamIscilik { get; set; }
        public decimal IndirimTutari { get; set; }
        public decimal GenelToplam { get; set; }
        public string KasiyerAdi { get; set; } = "Kaan Mert KEKLİK";
        public string Aciklama { get; set; } = string.Empty;
        public List<SatisKalemi> Kalemler { get; set; } = new List<SatisKalemi>();

        public string IslemTuruMetni => IslemTuru == IslemTuru.Satis ? "SATIŞ" : "BOZDURMA (ALIŞ)";

        public string OdemeYontemiMetni => OdemeYontemi switch
        {
            OdemeYontemi.Nakit => "Nakit",
            OdemeYontemi.KrediKarti => "Kredi Kartı",
            OdemeYontemi.HavaleEft => "Havale / EFT",
            OdemeYontemi.Karisik => "Karışık",
            _ => "Nakit"
        };

        public void ToplamlariYenidenHesapla()
        {
            AraToplam = Math.Round(Kalemler.Sum(k => k.AraToplam), 2);
            ToplamIscilik = Math.Round(Kalemler.Sum(k => k.IscilikTutari), 2);
            decimal brut = Math.Round(Kalemler.Sum(k => k.GenelTutar), 2);
            GenelToplam = Math.Max(0m, Math.Round(brut - IndirimTutari, 2));
        }
    }

    public sealed class GunlukOzetDto
    {
        public int BugunkuIslemSayisi { get; set; }
        public decimal BugunkuSatisCirosu { get; set; }
        public decimal BugunkuBozdurmaTutari { get; set; }
        public decimal NetKasaAkisi => BugunkuSatisCirosu - BugunkuBozdurmaTutari;
        public decimal TahminiKar { get; set; }
        public decimal ToplamStokDegeri { get; set; }
        public int KritikStokSayisi { get; set; }
        public string EnCokSatanAltin { get; set; } = "-";
    }

    public sealed class SatisDagilimDto
    {
        public string AltinAdi { get; set; } = string.Empty;
        public decimal ToplamTutar { get; set; }
        public decimal ToplamMiktar { get; set; }
    }
}
