using System;

namespace AureliaAI_Kuyumculuk.Models
{
    public sealed class KurGecmisiKaydi
    {
        public int Id { get; set; }
        public string AltinKodu { get; set; } = string.Empty;
        public string AltinAdi { get; set; } = string.Empty;
        public decimal AlisFiyati { get; set; }
        public decimal SatisFiyati { get; set; }
        public DateTime KayitZamani { get; set; }
        public string Kaynak { get; set; } = string.Empty;
    }

    public sealed class Musteri
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string TcVergiNo { get; set; } = string.Empty;
        public string Eposta { get; set; } = string.Empty;
        public string Notlar { get; set; } = string.Empty;
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public decimal ToplamIslemHacmi { get; set; }

        public override string ToString() => string.IsNullOrWhiteSpace(Telefon) ? AdSoyad : $"{AdSoyad} ({Telefon})";
    }
}
