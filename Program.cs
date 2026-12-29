using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Forms;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Reports;
using AureliaAI_Kuyumculuk.Services;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.UserSkins;
using DevExpress.XtraEditors;

namespace AureliaAI_Kuyumculuk
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            BonusSkins.Register();
            SkinManager.EnableFormSkins();
            WindowsFormsSettings.ForceDirectXPaint();
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2019Black);

            try
            {
                IVeritabaniServisi db = new SqliteVeritabaniServisi();
                db.VeritabaniniHazirla();

                IKurServisi kurServisi = new CanliKurServisi(db);
                IYapayZekaServisi aiServisi = new HibritYapayZekaServisi(db);
                var fisServisi = new FisYazdirmaServisi(db);

                if (args.Length > 0 && args[0] == "--selftest")
                {
                    CalistirOtomatikTest(db, kurServisi, aiServisi);
                    return;
                }

                Kullanici aktifKullanici = null;
                bool captureModu = args.Length > 1 && args[0] == "--capture";

                if (!captureModu)
                {
                    using var login = new LoginForm(db);
                    if (login.ShowDialog() != DialogResult.OK)
                        return;
                    aktifKullanici = login.GirisYapanKullanici;
                }

                var mainForm = new MainForm(db, kurServisi, aiServisi, fisServisi, aktifKullanici);

                if (captureModu)
                {
                    string ciktiKlasoru = args[1];
                    Directory.CreateDirectory(ciktiKlasoru);

                    // 1) Fatura & Z-Raporu yüksek çözünürlüklü çıktıları
                    var ilkSatis = db.SatislariGetir(5).FirstOrDefault();
                    if (ilkSatis != null)
                    {
                        using var fbmp = LuksFaturaOnizlemeForm.FaturaGorseliCiz(db.SatisDetayGetir(ilkSatis.Id), db.AyarlariGetir());
                        fbmp.Save(Path.Combine(ciktiKlasoru, "10_fatura.png"), System.Drawing.Imaging.ImageFormat.Png);
                    }
                    using (var zbmp = LuksFaturaOnizlemeForm.ZRaporuGorseliCiz(db.GunlukOzetGetir(), db.TumAltinUrunleriniGetir(), db.SatislariGetir(50), "Kaan Mert KEKLİK"))
                        zbmp.Save(Path.Combine(ciktiKlasoru, "11_zrapor.png"), System.Drawing.Imaging.ImageFormat.Png);

                    // 2) LoginForm ekran görüntüsü
                    using (var lf = new LoginForm(db))
                    {
                        lf.Show();
                        lf.Refresh();
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(350);
                        EkranGoruntusuAl(lf, Path.Combine(ciktiKlasoru, "01_login.png"));
                        lf.Close();
                    }

                    // 3) Ana sekmeler + yardımcı pencereler
                    int adim = 0;
                    string[] sekmeAdlari = { "02_dashboard.png", "03_pos.png", "04_ai.png", "05_stok.png", "06_gecmis.png" };
                    var t = new System.Windows.Forms.Timer { Interval = 950 };
                    t.Tick += (_, _) =>
                    {
                        t.Stop();
                        if (adim < 5)
                        {
                            mainForm.SayfaAc(adim);
                            mainForm.Refresh();
                            Application.DoEvents();
                            System.Threading.Thread.Sleep(250);
                            EkranGoruntusuAl(mainForm, Path.Combine(ciktiKlasoru, sekmeAdlari[adim]));
                            adim++;
                            t.Start();
                        }
                        else if (adim == 5)
                        {
                            using (var cf = new AltinCeviriciForm(db, 51.64m, 55.18m))
                            {
                                cf.Show(mainForm);
                                cf.Refresh();
                                Application.DoEvents();
                                System.Threading.Thread.Sleep(300);
                                EkranGoruntusuAl(cf, Path.Combine(ciktiKlasoru, "07_cevirici.png"));
                                cf.Close();
                            }
                            using (var af = new KurAlarmForm(db, new KurAlarmServisi(db), new Kullanici { AdSoyad = "Kaan Mert KEKLİK", Rol = "Yönetici" }))
                            {
                                af.Show(mainForm);
                                af.Refresh();
                                Application.DoEvents();
                                System.Threading.Thread.Sleep(300);
                                EkranGoruntusuAl(af, Path.Combine(ciktiKlasoru, "08_alarm.png"));
                                af.Close();
                            }
                            using (var mf = new MusteriKurEkraniForm())
                            {
                                mf.WindowState = FormWindowState.Normal;
                                mf.Size = new Size(1280, 760);
                                mf.StartPosition = FormStartPosition.CenterScreen;
                                mf.KurlariGuncelle(db.TumAltinUrunleriniGetir(), 51.64m, 55.18m, 69.66m);
                                mf.Show(mainForm);
                                mf.Refresh();
                                Application.DoEvents();
                                System.Threading.Thread.Sleep(350);
                                EkranGoruntusuAl(mf, Path.Combine(ciktiKlasoru, "09_musteri_ekrani.png"));
                                mf.Close();
                            }
                            mainForm.Close();
                        }
                    };
                    mainForm.Shown += (_, _) => t.Start();
                }

                Application.Run(mainForm);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    $"Uygulama başlatılırken beklenmeyen bir hata oluştu:\n{ex.Message}",
                    "Keklik Kuyumculuk — Başlatma Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static void EkranGoruntusuAl(Form form, string dosyaYolu)
        {
            var bounds = form.Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            using var bmp = new Bitmap(bounds.Width, bounds.Height);
            using (var g = Graphics.FromImage(bmp))
                g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            bmp.Save(dosyaYolu, System.Drawing.Imaging.ImageFormat.Png);
        }

        private static void CalistirOtomatikTest(IVeritabaniServisi db, IKurServisi kurServisi, IYapayZekaServisi aiServisi)
        {
            string logYolu = Path.Combine(AppContext.BaseDirectory, "selftest_sonuc.txt");
            var log = new System.Text.StringBuilder();

            // 1) SHA-256 Kullanıcı Girişi testi
            var uAdmin = db.GirisDogrula("admin", "1234");
            var uYanlis = db.GirisDogrula("admin", "yanlis");
            if (uAdmin == null || uYanlis != null) throw new Exception("Login doğrulaması başarısız!");
            log.AppendLine($"[1/10] LOGIN_SHA256: OK ({uAdmin.AdSoyad} - {uAdmin.Rol})");

            // 2) Canlı hibrit kur (Kapalıçarşı + 7/24 Spot PAXG) testi
            var kur1 = kurServisi.CanliKurlariGuncelleAsync().GetAwaiter().GetResult();
            System.Threading.Thread.Sleep(2500);
            var kur2 = kurServisi.CanliKurlariGuncelleAsync().GetAwaiter().GetResult();
            var urunler = db.TumAltinUrunleriniGetir();
            log.AppendLine($"[2/10] CANLI_HIBRIT_KUR: Canli={kur1.CanliApidenMi}, Kaynak={kur1.KaynakAdi}, Ons=${kur2.OnsUsd:N2}, Gram={urunler.First(u => u.Kod == "GRAM").SatisFiyati:N2}");

            // 3) Müşteri ekleme
            int yeniMusId = db.MusteriEkle(new Musteri { AdSoyad = "Test Müşteri", Telefon = "0533 000 11 22", TcVergiNo = "11111111110" });
            log.AppendLine($"[3/10] MUSTERI_EKLE: YeniId={yeniMusId}");

            // 4) Emanet Altın & Veresiye testi
            int emId = db.EmanetEkle(new EmanetKaydi { MusteriId = yeniMusId, MusteriAdi = "Test Müşteri", AltinKodu = "CEYREK", AltinAdi = "Çeyrek Altın", Miktar = 3, Birim = "Adet", Tur = EmanetTuru.MusteriEmaneti, Aciklama = "Test emanet" });
            var emanetler = db.EmanetleriGetir();
            db.EmanetTeslimEt(emId);
            log.AppendLine($"[4/10] EMANET_ALTIN: Toplam={emanetler.Count}, CanliDeger={emanetler.First(e => e.Id == emId).CanliTlDegeri:N2}");

            // 5) AI Akıllı Sepet + Satış 1
            var sepetOgeleri = aiServisi.AkilliSepetAyristir("2 çeyrek ve 10.5 gram 22 ayar bilezik %5 işçilik ekle");
            var ceyrek = urunler.First(u => u.Kod == "CEYREK");
            decimal oncekiStok = ceyrek.StokMiktari;

            var satis1 = new Satis { MusteriId = yeniMusId, MusteriAdi = "Test Müşteri", IslemTuru = IslemTuru.Satis, OdemeYontemi = OdemeYontemi.Nakit, KasiyerAdi = uAdmin.AdSoyad };
            foreach (var o in sepetOgeleri)
            {
                var u = urunler.First(x => x.Kod == o.AltinKodu);
                decimal ara = Math.Round(o.Miktar * u.SatisFiyati, 2);
                decimal gen = u.SatisTutariHesapla(o.Miktar, o.IscilikOrani);
                satis1.Kalemler.Add(new SatisKalemi
                {
                    AltinUrunuId = u.Id, AltinKodu = u.Kod, AltinAdi = u.Ad, Ayar = u.Ayar, Birim = u.Birim,
                    Miktar = o.Miktar, BirimFiyat = u.SatisFiyati, IscilikOrani = o.IscilikOrani,
                    IscilikTutari = Math.Max(0, gen - ara), AraToplam = ara, GenelTutar = gen
                });
            }
            var kayit1 = db.SatisKaydet(satis1);
            log.AppendLine($"[5/10] SATIS_1: FisNo={kayit1.FisNo}, Toplam={kayit1.GenelToplam:N2}, Stok={oncekiStok}->{db.AltinUrunuGetirKodla("CEYREK").StokMiktari}");

            // 6) Ardışık 2. Satış
            var gram = db.AltinUrunuGetirKodla("GRAM");
            var kayit2 = db.SatisKaydet(new Satis
            {
                MusteriId = 0, MusteriAdi = "Perakende Müşteri", IslemTuru = IslemTuru.Satis, OdemeYontemi = OdemeYontemi.KrediKarti,
                Kalemler = new() { new SatisKalemi { AltinUrunuId = gram.Id, AltinKodu = gram.Kod, AltinAdi = gram.Ad, Ayar = gram.Ayar, Birim = gram.Birim, Miktar = 2m, BirimFiyat = gram.SatisFiyati, IscilikOrani = 0.5m, IscilikTutari = gram.IscilikTutariHesapla(2m, 0.5m), AraToplam = 2m * gram.SatisFiyati, GenelTutar = gram.SatisTutariHesapla(2m, 0.5m) } }
            });
            log.AppendLine($"[6/10] SATIS_2: FisNo={kayit2.FisNo}, Toplam={kayit2.GenelToplam:N2}");

            // 7) Bozdurma + Yetersiz Stok Koruması
            var kayit3 = db.SatisKaydet(new Satis
            {
                MusteriId = yeniMusId, MusteriAdi = "Test Müşteri", IslemTuru = IslemTuru.Bozdurma, OdemeYontemi = OdemeYontemi.Nakit,
                Kalemler = new() { new SatisKalemi { AltinUrunuId = ceyrek.Id, AltinKodu = ceyrek.Kod, AltinAdi = ceyrek.Ad, Ayar = ceyrek.Ayar, Birim = ceyrek.Birim, Miktar = 1m, BirimFiyat = ceyrek.AlisFiyati, AraToplam = ceyrek.AlisFiyati, GenelTutar = ceyrek.AlisTutariHesapla(1m) } }
            });
            bool yetersizOk = false;
            try
            {
                db.SatisKaydet(new Satis { MusteriId = 1, MusteriAdi = "Test", IslemTuru = IslemTuru.Satis, Kalemler = new() { new SatisKalemi { AltinUrunuId = ceyrek.Id, AltinKodu = "CEYREK", AltinAdi = "Çeyrek Altın", Ayar = 22, Birim = "Adet", Miktar = 9999m, BirimFiyat = 1m, AraToplam = 1m, GenelTutar = 1m } } });
            }
            catch (YetersizStokException) { yetersizOk = true; }
            if (!yetersizOk) throw new Exception("Stok koruma çalışmadı!");
            log.AppendLine($"[7/10] BOZDURMA_VE_STOK_KORUMA: FisNo={kayit3.FisNo}, YetersizStokException=OK");

            // 8) Filigransız Lüks Çift-QR Fatura Görseli + PDF
            string temizPng = Path.Combine(AppContext.BaseDirectory, "clean_invoice_qa.png");
            using (var bmp = LuksFaturaOnizlemeForm.FaturaGorseliCiz(db.SatisDetayGetir(kayit1.Id), db.AyarlariGetir()))
                bmp.Save(temizPng, System.Drawing.Imaging.ImageFormat.Png);
            log.AppendLine($"[8/10] FILIGRANSIZ_LUKS_FATURA: PNG={new FileInfo(temizPng).Length}B");

            // 9) Filigransız Gün Sonu Z-Raporu
            string zPng = Path.Combine(AppContext.BaseDirectory, "clean_zrapor_qa.png");
            using (var zbmp = LuksFaturaOnizlemeForm.ZRaporuGorseliCiz(db.GunlukOzetGetir(), db.TumAltinUrunleriniGetir(), db.SatislariGetir(50), uAdmin.AdSoyad))
                zbmp.Save(zPng, System.Drawing.Imaging.ImageFormat.Png);
            log.AppendLine($"[9/10] FILIGRANSIZ_Z_RAPORU: PNG={new FileInfo(zPng).Length}B");

            // 10) AI Trend & Bütçe Danışmanı
            var trend = aiServisi.TrendAnaliziYap("GRAM");
            var aiYanit = aiServisi.DanismanaSorAsync("100.000 TL bütçe ile ne önerirsin?").GetAwaiter().GetResult();
            log.AppendLine($"[10/13] AI_MOTORU: Trend={trend.Sinyal} ({trend.TahminiSonrakiFiyat:N2}), Yanit={aiYanit.Icerik.Length} karakter");

            // 11) Denetim Logları (Audit Trail)
            db.LogEkle(uAdmin.AdSoyad, uAdmin.Rol, "TEST", "Otomatik denetim izi doğrulaması.");
            var loglar = db.LoglariGetir(50);
            if (loglar.Count < 2) throw new Exception("Audit log kaydı başarısız!");
            log.AppendLine($"[11/13] DENETIM_LOGLARI: KayitSayisi={loglar.Count}");

            // 12) C# Event / Delegate Canlı Kur Alarmı
            var alarmServisi = new KurAlarmServisi(db);
            bool eventTetiklendi = false;
            alarmServisi.AlarmTetiklendi += (_, ev) => { eventTetiklendi = !string.IsNullOrWhiteSpace(ev.Mesaj); };
            int alId = db.KurAlarmiEkle(new KurAlarmi
            {
                AltinKodu = "GRAM", AltinAdi = "Gram Altın (24K)",
                Yon = AlarmYonu.UstuneCikinca, HedefFiyat = 100m, Not = "Event/Delegate selftest"
            });
            int tetiklenen = alarmServisi.AlarmlariKontrolEt(db.TumAltinUrunleriniGetir(), uAdmin.AdSoyad, uAdmin.Rol);
            if (!eventTetiklendi || tetiklenen < 1) throw new Exception("KurAlarmServisi Event/Delegate tetiklenmedi!");
            db.KurAlarmiSil(alId);
            log.AppendLine($"[12/13] KUR_ALARMI_EVENT_DELEGATE: Tetiklenen={tetiklenen}, EventOK={eventTetiklendi}");

            // 13) SQLite Online Hot Backup
            string yedekYol = Path.Combine(AppContext.BaseDirectory, "selftest_backup.db");
            db.VeritabaniYedekle(yedekYol);
            long yedekBoyut = new FileInfo(yedekYol).Length;
            File.Delete(yedekYol);
            if (yedekBoyut < 4096) throw new Exception("SQLite sıcak yedek boyutu geçersiz!");
            log.AppendLine($"[13/13] SQLITE_HOT_BACKUP: Boyut={yedekBoyut}B");

            log.AppendLine("SONUC=TUM_13_TEST_BASARILI");

            File.WriteAllText(logYolu, log.ToString());
        }
    }
}
