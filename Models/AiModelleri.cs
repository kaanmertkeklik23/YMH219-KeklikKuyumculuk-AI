using System;
using System.Collections.Generic;

namespace AureliaAI_Kuyumculuk.Models
{
    public enum AiSaglayiciTuru
    {
        YerlesikAkilliMotor,
        GeminiBulut,
        OpenAiBulut,
        GroqBulut,
        DeepSeekBulut,
        OllamaYerel
    }

    public sealed class AiAyarlari
    {
        public AiSaglayiciTuru Saglayici { get; set; } = AiSaglayiciTuru.YerlesikAkilliMotor;
        public string ApiAnahtari { get; set; } = string.Empty;
        public string ModelAdi { get; set; } = "gemini-2.5-flash";
        public string EndpointUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/models/";
        public string MagazaAdi { get; set; } = "KEKLİK KUYUMCULUK — Zihni Keklik";
        public string MagazaAdres { get; set; } = "İzzetpaşa Mah. Hürriyet Cad. İzzetpaşa Camii Pasajı No: 82/A, Elazığ";
        public string MagazaTelefon { get; set; } = "0532 516 44 23";
        public string VergiDairesiNo { get; set; } = "Elazığ Kuyumcular Esnaf Odası • @keklikkuyumculuk";
    }

    public sealed class AiSohbetMesaji
    {
        public string Gonderen { get; set; } = "Kullanıcı";
        public bool YapayZekaMi { get; set; }
        public string Icerik { get; set; } = string.Empty;
        public DateTime Zaman { get; set; } = DateTime.Now;
        public string MotorEtiketi { get; set; } = "Keklik AI";
        public long GecikmeMs { get; set; }
    }

    public sealed class TrendAnalizSonucu
    {
        public string AltinKodu { get; set; } = string.Empty;
        public string AltinAdi { get; set; } = string.Empty;
        public decimal GuncelFiyat { get; set; }
        public decimal HareketliOrtalama { get; set; }
        public decimal SonPeriyotDegisimYuzde { get; set; }
        public decimal TahminiSonrakiFiyat { get; set; }
        public decimal VolatiliteYuzde { get; set; }
        public string Sinyal { get; set; } = "YATAY";
        public int GuvenYuzdesi { get; set; } = 74;
        public string OzetYorum { get; set; } = string.Empty;
    }

    public sealed class AkilliSepetOgesi
    {
        public string AltinKodu { get; set; } = string.Empty;
        public decimal Miktar { get; set; }
        public decimal IscilikOrani { get; set; }
        public string KaynakMetin { get; set; } = string.Empty;
    }

    public sealed class KurGuncellemeSonucu
    {
        public bool CanliApidenMi { get; set; }
        public string KaynakAdi { get; set; } = string.Empty;
        public string PiyasaSaatEtiketi { get; set; } = string.Empty;
        public DateTime GuncellemeZamani { get; set; } = DateTime.Now;
        public int GuncellenenSayi { get; set; }
        public decimal UsdSatis { get; set; }
        public decimal EurSatis { get; set; }
        public decimal GumusSatis { get; set; }
        public decimal OnsUsd { get; set; }
        public Dictionary<string, decimal> SonDegisimFarklari { get; set; } = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        public string BilgiMesaji { get; set; } = string.Empty;
        public List<AltinUrunu> GuncelUrunler { get; set; } = new List<AltinUrunu>();
    }
}
