using System.Collections.Generic;
using AureliaAI_Kuyumculuk.Models;

namespace AureliaAI_Kuyumculuk.Data
{
    /// <summary>
    /// Veritabanı işlemlerini soyutlayan repository arayüzü.
    /// </summary>
    public interface IVeritabaniServisi
    {
        string VeritabaniYolu { get; }
        void VeritabaniniHazirla();

        // Altın ürünleri & kurlar
        List<AltinUrunu> TumAltinUrunleriniGetir();
        AltinUrunu AltinUrunuGetirKodla(string kod);
        void AltinKurlariniGuncelleVeGecmiseYaz(IEnumerable<AltinUrunu> urunler, string kaynak);
        void AltinUrunuKaydetVeyaGuncelle(AltinUrunu urun);
        void StokGuncelle(int urunId, decimal yeniStok);
        List<KurGecmisiKaydi> KurGecmisiniGetir(string altinKodu, int sonKayitSayisi = 30);

        // Müşteriler
        List<Musteri> MusterileriGetir();
        int MusteriEkle(Musteri musteri);

        // Satışlar & Fiş
        Satis SatisKaydet(Satis satis);
        List<Satis> SatislariGetir(int sonKayitSayisi = 100);
        Satis SatisDetayGetir(int satisId);
        GunlukOzetDto GunlukOzetGetir();
        List<SatisDagilimDto> SatisDagiliminiGetir();

        // Sistem & AI ayarları
        AiAyarlari AyarlariGetir();
        void AyarlariKaydet(AiAyarlari ayarlar);

        // Kullanıcı girişi & Emanet Altın / Veresiye
        Kullanici GirisDogrula(string kullaniciAdi, string sifre);
        List<EmanetKaydi> EmanetleriGetir();
        int EmanetEkle(EmanetKaydi kayit);
        void EmanetTeslimEt(int emanetId);

        // Denetim Logları (Audit Trail), Kur Alarmları ve SQLite Sıcak Yedekleme
        void LogEkle(string kullaniciAdi, string rol, string islemTuru, string detay);
        List<IslemLogu> LoglariGetir(int sonKayitSayisi = 250);
        string VeritabaniYedekle(string hedefDosyaYolu);
        List<KurAlarmi> KurAlarmlariniGetir();
        int KurAlarmiEkle(KurAlarmi alarm);
        void KurAlarmiSil(int alarmId);
        void KurAlarmiTetiklendiIsaretle(int alarmId);
    }
}
