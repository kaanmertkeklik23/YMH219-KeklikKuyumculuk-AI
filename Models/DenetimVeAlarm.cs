using System;

namespace AureliaAI_Kuyumculuk.Models
{
    /// <summary>
    /// Rol tabanlı güvenlik ve denetim izi (Audit Log) kaydı.
    /// Her kritik sistem olayı (Giriş, Satış, Bozdurma, Stok, Kur, Yedekleme, Alarm) zaman damgasıyla kaydedilir.
    /// </summary>
    public sealed class IslemLogu
    {
        public int Id { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;
        public string KullaniciAdi { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string IslemTuru { get; set; } = string.Empty;
        public string Detay { get; set; } = string.Empty;
    }

    public enum AlarmYonu
    {
        UstuneCikinca,
        AltinaDusunce
    }

    /// <summary>
    /// Canlı altın kuru hedef fiyat alarmı (C# Event / Delegate deseniyle değerlendirilir).
    /// </summary>
    public sealed class KurAlarmi
    {
        public int Id { get; set; }
        public string AltinKodu { get; set; } = "GRAM";
        public string AltinAdi { get; set; } = "Gram Altın (24K)";
        public AlarmYonu Yon { get; set; } = AlarmYonu.UstuneCikinca;
        public decimal HedefFiyat { get; set; }
        public bool Aktif { get; set; } = true;
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime? TetiklenmeTarihi { get; set; }
        public string Not { get; set; } = string.Empty;

        public string KosulMetni => Yon == AlarmYonu.UstuneCikinca
            ? $"≥ {HedefFiyat:N2} ₺ (Üzerine Çıkınca)"
            : $"≤ {HedefFiyat:N2} ₺ (Altına Düşünce)";

        public string DurumMetni => Aktif
            ? "● AKTİF (İzleniyor)"
            : (TetiklenmeTarihi.HasValue ? $"✓ TETİKLENDİ ({TetiklenmeTarihi.Value:HH:mm})" : "Pasif");
    }
}
