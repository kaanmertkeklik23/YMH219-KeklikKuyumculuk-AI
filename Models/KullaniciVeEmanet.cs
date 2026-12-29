using System;

namespace AureliaAI_Kuyumculuk.Models
{
    public sealed class Kullanici
    {
        public int Id { get; set; }
        public string KullaniciAdi { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string Rol { get; set; } = "Yönetici";
        public bool Aktif { get; set; } = true;
    }

    public enum EmanetTuru
    {
        MusteriEmaneti,
        VeresiyeAlacak
    }

    /// <summary>
    /// Gerçek kuyumcularda müşteri emanet altın ve has/adet bazlı veresiye cari kayıt modeli.
    /// </summary>
    public sealed class EmanetKaydi
    {
        public int Id { get; set; }
        public int MusteriId { get; set; }
        public string MusteriAdi { get; set; } = string.Empty;
        public string AltinKodu { get; set; } = string.Empty;
        public string AltinAdi { get; set; } = string.Empty;
        public decimal Miktar { get; set; }
        public string Birim { get; set; } = "Gram";
        public EmanetTuru Tur { get; set; } = EmanetTuru.MusteriEmaneti;
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public bool TeslimEdildi { get; set; }
        public string Aciklama { get; set; } = string.Empty;
        public decimal CanliTlDegeri { get; set; }

        public string TurMetni => Tur == EmanetTuru.MusteriEmaneti ? "Müşteri Emaneti" : "Veresiye (Alacak)";
        public string DurumMetni => TeslimEdildi ? "Teslim Edildi" : "Açık Kayıt";
    }
}
