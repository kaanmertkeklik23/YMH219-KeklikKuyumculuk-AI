using System;
using System.Collections.Generic;
using System.Linq;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;

namespace AureliaAI_Kuyumculuk.Services
{
    /// <summary>
    /// C# Delegate tanımı: Canlı kur hedef fiyata ulaştığında tetiklenecek olay imzası.
    /// </summary>
    public delegate void KurAlarmTetiklendiHandler(object sender, KurAlarmEventArgs e);

    /// <summary>
    /// Kur alarmı tetiklendiğinde abonelere (UI, Bildirim, Log) taşınan olay argümanları.
    /// </summary>
    public sealed class KurAlarmEventArgs : EventArgs
    {
        public KurAlarmi Alarm { get; }
        public decimal GuncelFiyat { get; }
        public DateTime TetiklenmeZamani { get; }
        public string Mesaj { get; }

        public KurAlarmEventArgs(KurAlarmi alarm, decimal guncelFiyat)
        {
            Alarm = alarm;
            GuncelFiyat = guncelFiyat;
            TetiklenmeZamani = DateTime.Now;
            string yonStr = alarm.Yon == AlarmYonu.UstuneCikinca ? "üzerine çıktı" : "altına düştü";
            Mesaj = $"{alarm.AltinAdi} satış fiyatı {guncelFiyat:N2} ₺ ile hedef ({alarm.HedefFiyat:N2} ₺) seviyesinin {yonStr}!"
                + (string.IsNullOrWhiteSpace(alarm.Not) ? "" : $" ({alarm.Not})");
        }
    }

    /// <summary>
    /// Observer / Event-Delegate tabanlı canlı kur alarm motoru.
    /// Her canlı kur güncellemesinde aktif alarmları kontrol eder, eşleşeni işaretler ve event fırlatır.
    /// </summary>
    public sealed class KurAlarmServisi
    {
        private readonly IVeritabaniServisi _db;

        /// <summary>
        /// Hedef fiyata ulaşıldığında fırlatılan C# olayı (Event).
        /// </summary>
        public event KurAlarmTetiklendiHandler AlarmTetiklendi;

        public KurAlarmServisi(IVeritabaniServisi db)
        {
            _db = db;
        }

        public int AlarmlariKontrolEt(IEnumerable<AltinUrunu> guncelUrunler, string aktifKullanici = "Sistem", string aktifRol = "Otomasyon")
        {
            var aktifAlarmlar = _db.KurAlarmlariniGetir().Where(a => a.Aktif).ToList();
            if (aktifAlarmlar.Count == 0) return 0;

            var urunSozluk = guncelUrunler.ToDictionary(u => u.Kod, u => u, StringComparer.OrdinalIgnoreCase);
            int tetiklenenSayisi = 0;

            foreach (var alarm in aktifAlarmlar)
            {
                if (!urunSozluk.TryGetValue(alarm.AltinKodu, out var urun)) continue;

                bool kosulSaglandi = alarm.Yon == AlarmYonu.UstuneCikinca
                    ? urun.SatisFiyati >= alarm.HedefFiyat
                    : urun.SatisFiyati <= alarm.HedefFiyat;

                if (!kosulSaglandi) continue;

                _db.KurAlarmiTetiklendiIsaretle(alarm.Id);
                alarm.Aktif = false;
                alarm.TetiklenmeTarihi = DateTime.Now;

                var args = new KurAlarmEventArgs(alarm, urun.SatisFiyati);
                _db.LogEkle(aktifKullanici, aktifRol, "KUR ALARMI", args.Mesaj);
                AlarmTetiklendi?.Invoke(this, args);
                tetiklenenSayisi++;
            }

            return tetiklenenSayisi;
        }
    }
}
