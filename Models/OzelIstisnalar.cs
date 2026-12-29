using System;

namespace AureliaAI_Kuyumculuk.Models
{
    /// <summary>
    /// Kuyumculuk otomasyonuna özgü tüm iş kuralı hatalarının temel sınıfı.
    /// </summary>
    public class KuyumculukIstisnasi : Exception
    {
        public KuyumculukIstisnasi(string mesaj) : base(mesaj) { }
        public KuyumculukIstisnasi(string mesaj, Exception icHata) : base(mesaj, icHata) { }
    }

    /// <summary>
    /// Satış sırasında talep edilen altın miktarı kasadaki stoktan fazla olduğunda fırlatılır.
    /// </summary>
    public sealed class YetersizStokException : KuyumculukIstisnasi
    {
        public string UrunAdi { get; }
        public decimal IstenenMiktar { get; }
        public decimal MevcutStok { get; }

        public YetersizStokException(string urunAdi, decimal istenenMiktar, decimal mevcutStok)
            : base($"'{urunAdi}' için yetersiz stok! İstenen: {istenenMiktar:N2}, Mevcut: {mevcutStok:N2}")
        {
            UrunAdi = urunAdi;
            IstenenMiktar = istenenMiktar;
            MevcutStok = mevcutStok;
        }
    }

    /// <summary>
    /// Canlı altın kuru servisine erişim veya veri ayrıştırma hatası oluştuğunda fırlatılır.
    /// </summary>
    public sealed class KurServisException : KuyumculukIstisnasi
    {
        public KurServisException(string mesaj, Exception icHata = null) : base(mesaj, icHata) { }
    }

    /// <summary>
    /// Geçersiz satış, negatif miktar veya tutarsız işlem parametrelerinde fırlatılır.
    /// </summary>
    public sealed class GecersizIslemException : KuyumculukIstisnasi
    {
        public GecersizIslemException(string mesaj) : base(mesaj) { }
    }
}
