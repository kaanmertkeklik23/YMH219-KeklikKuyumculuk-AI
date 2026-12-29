using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Controls;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Services;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AureliaAI_Kuyumculuk.Forms
{
    /// <summary>
    /// Keklik Kuyumculuk — Zihni Keklik V4 Final Showroom Kabuğu:
    /// 5 Saniyelik Gerçek Canlı Spot + Kapalıçarşı Akışı, Rol Tabanlı Kullanıcı, Z-Raporu, Emanet Kasa ve Müşteri Ekranı.
    /// </summary>
    public sealed class MainForm : FluentDesignForm
    {
        private readonly IVeritabaniServisi _db;
        private readonly IKurServisi _kurServisi;
        private readonly IYapayZekaServisi _aiServisi;
        private readonly FisYazdirmaServisi _fisServisi;
        private readonly KurAlarmServisi _alarmServisi;
        private readonly Kullanici _aktifKullanici;
        private readonly bool _yoneticiYetkili;

        private LuksSidebarControl _sidebar;
        private NavigationFrame _navFrame;
        private AlertControl _alertControl;
        private System.Windows.Forms.Timer _otomatikKurTimer;
        private System.Windows.Forms.Timer _geriSayimTimer;
        private System.Windows.Forms.Timer _flashSifirlaTimer;
        private int _kalanSaniye = 5;
        private LabelControl _lblCanliTicker;
        private LabelControl _lblCanliDurum;
        private ComboBoxEdit _cmbYenilemeHizi;

        private DashboardControl _dashboardView;
        private SatisPosControl _satisView;
        private YapayZekaControl _aiView;
        private StokKurControl _stokView;
        private GecmisMusteriControl _gecmisView;
        private MusteriKurEkraniForm _musteriEkrani;

        private bool _kurCekiliyor;
        private bool _nabizAcik;
        private decimal _sonUsd = 51.64m, _sonEur = 55.18m, _sonGumus = 69.66m, _sonOns = 3525.80m;

        public MainForm(
            IVeritabaniServisi db,
            IKurServisi kurServisi,
            IYapayZekaServisi aiServisi,
            FisYazdirmaServisi fisServisi,
            Kullanici aktifKullanici = null)
        {
            _db = db;
            _kurServisi = kurServisi;
            _aiServisi = aiServisi;
            _fisServisi = fisServisi;
            _aktifKullanici = aktifKullanici ?? new Kullanici { AdSoyad = "Kaan Mert KEKLİK", Rol = "Yönetici" };
            _yoneticiYetkili = !string.Equals(_aktifKullanici.Rol, "Kasiyer", StringComparison.OrdinalIgnoreCase);

            _alarmServisi = new KurAlarmServisi(_db);
            _alarmServisi.AlarmTetiklendi += OnKurAlarmTetiklendi;
            _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "GİRİŞ", $"Oturum açıldı (Rol: {_aktifKullanici.Rol}).");

            TemaPaleti.DpiOlceginiBaslat(this);

            Text = "KEKLİK KUYUMCULUK — Zihni Keklik | Yapay Zeka Destekli Kuyumculuk Otomasyonu";
            WindowState = FormWindowState.Maximized;
            Size = new Size(TemaPaleti.S(1460), TemaPaleti.S(860));
            MinimumSize = new Size(TemaPaleti.S(1180), TemaPaleti.S(720));
            StartPosition = FormStartPosition.CenterScreen;
            EnableAcrylicAccent = false;

            BilesenleriKur();
            Load += async (_, _) => await IlkAcilisKurYukleAsync();
        }

        private void BilesenleriKur()
        {
            _alertControl = new AlertControl
            {
                AutoFormDelay = 3400,
                ShowCloseButton = true,
                ShowPinButton = false
            };

            // 1) Lüks Vektör İkonlu Sol Menü
            _sidebar = new LuksSidebarControl();
            _sidebar.KullaniciBilgisiniAyarla(_aktifKullanici.AdSoyad, _aktifKullanici.Rol);
            _sidebar.SayfaSecildi += idx => SayfaAc(idx);
            _sidebar.MusteriEkraniIstendi += MusteriEkraniniAc;
            _sidebar.AltinCeviriciIstendi += () => { using var f = new AltinCeviriciForm(_db, _sonUsd, _sonEur); f.ShowDialog(this); };
            _sidebar.KurAlarmlariIstendi += KurAlarmlariniAc;

            // 2) Üst Canlı Piyasa & ONS Şeridi + Saniye Hız Seçici
            var ustBar = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(16), TemaPaleti.S(6), TemaPaleti.S(16), TemaPaleti.S(6)), ustVurgu: true, vurguRengi: TemaPaleti.Altin);
            ustBar.Dock = DockStyle.Top;
            ustBar.Height = TemaPaleti.S(48);

            var sagKontrol = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = TemaPaleti.S(246),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, TemaPaleti.S(3), 0, 0)
            };

            _cmbYenilemeHizi = new ComboBoxEdit { Width = TemaPaleti.S(126) };
            _cmbYenilemeHizi.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbYenilemeHizi.Properties.Items.AddRange(new object[]
            {
                "Canlı: 5 sn",
                "Normal: 10 sn",
                "Ekonomik: 30 sn",
                "Manuel Mod"
            });
            _cmbYenilemeHizi.SelectedIndex = 0;
            _cmbYenilemeHizi.SelectedIndexChanged += (_, _) => YenilemeHiziniAyarla();

            _lblCanliDurum = new LabelControl { Text = "● CANLI (5sn)  ", Padding = new Padding(0, TemaPaleti.S(5), TemaPaleti.S(6), 0) };
            _lblCanliDurum.Appearance.Font = new Font("Segoe UI Semibold", 8.4f);
            _lblCanliDurum.Appearance.ForeColor = TemaPaleti.Yesil;
            _lblCanliDurum.Appearance.Options.UseFont = true;
            _lblCanliDurum.Appearance.Options.UseForeColor = true;

            sagKontrol.Controls.Add(_cmbYenilemeHizi);
            sagKontrol.Controls.Add(_lblCanliDurum);
            ustBar.Controls.Add(sagKontrol);

            _lblCanliTicker = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "Canlı Kapalıçarşı & 7/24 Spot Altın akışı bağlanıyor..."
            };
            _lblCanliTicker.Appearance.Font = new Font("Segoe UI Semibold", 8.9f);
            _lblCanliTicker.Appearance.ForeColor = TemaPaleti.Altin;
            _lblCanliTicker.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            _lblCanliTicker.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
            _lblCanliTicker.Appearance.Options.UseFont = true;
            _lblCanliTicker.Appearance.Options.UseForeColor = true;
            _lblCanliTicker.Appearance.Options.UseTextOptions = true;
            ustBar.Controls.Add(_lblCanliTicker);
            _lblCanliTicker.BringToFront();

            // 3) Orta DevExpress NavigationFrame + 5 Ekran
            _navFrame = new NavigationFrame
            {
                Dock = DockStyle.Fill,
                AllowTransitionAnimation = DevExpress.Utils.DefaultBoolean.False
            };

            _dashboardView = new DashboardControl(_db, _aiServisi, _yoneticiYetkili);
            _satisView = new SatisPosControl(_db, _aiServisi, _fisServisi) { AktifKasiyerAdi = _aktifKullanici.AdSoyad };
            _aiView = new YapayZekaControl(_db, _aiServisi);
            _stokView = new StokKurControl(_db, _aktifKullanici);
            _gecmisView = new GecmisMusteriControl(_db, _fisServisi, _aktifKullanici);

            _dashboardView.CanliKurGuncelleIstendi += async () => await KurlariCanliGuncelleAsync(kullaniciTetikledi: true);
            _dashboardView.SimulasyonGuncelleIstendi += () => SimulasyonUygulaVeYenile();
            _dashboardView.HizliSatisaGitIstendi += () => SayfaAc(1);
            _dashboardView.ZRaporuIstendi += () =>
            {
                _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "Z-RAPORU", "Gün Sonu Z-Raporu görüntülendi.");
                _fisServisi.ZRaporuOnizle(_aktifKullanici.AdSoyad);
            };

            _satisView.SatisTamamlandi += satis =>
            {
                string logTur = satis.IslemTuru == IslemTuru.Satis ? "SATIŞ" : "BOZDURMA";
                _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, logTur,
                    $"{satis.FisNo} • {satis.MusteriAdi} • {satis.Kalemler.Count} kalem • Toplam: {satis.GenelToplam:N2} ₺ ({satis.OdemeYontemiMetni})");
                TumEkranlariYenile();
                BildirimGoster("Keklik Kuyumculuk — İşlem Kaydedildi", $"{satis.FisNo} ({satis.IslemTuruMetni}) • Toplam: {satis.GenelToplam:N2} ₺");
            };

            _stokView.CanliKurGuncelleIstendi += async () => await KurlariCanliGuncelleAsync(kullaniciTetikledi: true);
            _stokView.StokVeyaKurDegisti += () => TumEkranlariYenile();
            _stokView.KurAlarmlariIstendi += KurAlarmlariniAc;
            _gecmisView.MusteriEklendi += () => _satisView.VerileriYenile();

            SayfaEkle(_dashboardView);
            SayfaEkle(_satisView);
            SayfaEkle(_aiView);
            SayfaEkle(_stokView);
            SayfaEkle(_gecmisView);

            var sagContainer = new FluentDesignFormContainer { Dock = DockStyle.Fill };
            sagContainer.Controls.Add(_navFrame);
            sagContainer.Controls.Add(ustBar);

            FluentDesignFormControl = new FluentDesignFormControl
            {
                Dock = DockStyle.Top,
                Height = TemaPaleti.S(30),
                Manager = null
            };

            Controls.Add(sagContainer);
            Controls.Add(_sidebar);
            Controls.Add(FluentDesignFormControl);
            TemaPaleti.TumEditorlereLuksStilUygula(this);

            // Varsayılan 5 SANİYEDE BİR gerçek canlı spot + Kapalıçarşı güncelleme + canlı geri sayım & 1.6sn flash sönümleme!
            _otomatikKurTimer = new System.Windows.Forms.Timer { Interval = 5_000 };
            _otomatikKurTimer.Tick += async (_, _) => await KurlariCanliGuncelleAsync(kullaniciTetikledi: false);
            _otomatikKurTimer.Start();

            _geriSayimTimer = new System.Windows.Forms.Timer { Interval = 1_000 };
            _geriSayimTimer.Tick += (_, _) =>
            {
                if (_cmbYenilemeHizi.SelectedIndex == 3) return;
                _kalanSaniye = Math.Max(1, _kalanSaniye - 1);
                _nabizAcik = !_nabizAcik;
                _lblCanliDurum.Text = $"{(_nabizAcik ? "●" : "◉")} CANLI ({_kalanSaniye}sn)  ";
            };
            _geriSayimTimer.Start();

            _flashSifirlaTimer = new System.Windows.Forms.Timer { Interval = 1_800 };
            _flashSifirlaTimer.Tick += (_, _) =>
            {
                _flashSifirlaTimer.Stop();
                if (_navFrame.SelectedPageIndex == 0)
                    _dashboardView.SadeceFlashTemizle();
            };

            AktifEkraniYenile(null, grafikleriCiz: true);
            TickerGuncelle(DateTime.Now.ToString("HH:mm:ss"));
        }

        public void SayfaAc(int index)
        {
            if (index >= 0 && index < _navFrame.Pages.Count)
            {
                _navFrame.SuspendLayout();
                _navFrame.SelectedPageIndex = index;
                _sidebar.SeciliSayfayiAyarla(index);
                AktifEkraniYenile(null, grafikleriCiz: true);
                _navFrame.ResumeLayout(true);
            }
        }

        private void MusteriEkraniniAc()
        {
            if (_musteriEkrani == null || _musteriEkrani.IsDisposed)
                _musteriEkrani = new MusteriKurEkraniForm();
            _musteriEkrani.KurlariGuncelle(_db.TumAltinUrunleriniGetir(), _sonUsd, _sonEur, _sonGumus);
            _musteriEkrani.Show();
            _musteriEkrani.BringToFront();
        }

        private void KurAlarmlariniAc()
        {
            using var form = new KurAlarmForm(_db, _alarmServisi, _aktifKullanici);
            form.ShowDialog(this);
            _sidebar.AktifAlarmSayisiniGuncelle(_db.KurAlarmlariniGetir().Count(a => a.Aktif));
            if (_navFrame.SelectedPageIndex == 4) _gecmisView.VerileriYenile();
        }

        private void OnKurAlarmTetiklendi(object sender, KurAlarmEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
            BildirimGoster("CANLI KUR ALARMI TETİKLENDİ!", e.Mesaj);
            _sidebar.AktifAlarmSayisiniGuncelle(_db.KurAlarmlariniGetir().Count(a => a.Aktif));
        }

        private void YenilemeHiziniAyarla()
        {
            switch (_cmbYenilemeHizi.SelectedIndex)
            {
                case 0:
                    _otomatikKurTimer.Interval = 5_000;
                    _otomatikKurTimer.Start();
                    _lblCanliDurum.Text = "● CANLI (5sn)  ";
                    _lblCanliDurum.Appearance.ForeColor = TemaPaleti.Yesil;
                    break;
                case 1:
                    _otomatikKurTimer.Interval = 10_000;
                    _otomatikKurTimer.Start();
                    _lblCanliDurum.Text = "● CANLI (10sn)  ";
                    _lblCanliDurum.Appearance.ForeColor = TemaPaleti.Yesil;
                    break;
                case 2:
                    _otomatikKurTimer.Interval = 30_000;
                    _otomatikKurTimer.Start();
                    _lblCanliDurum.Text = "● CANLI (30sn)  ";
                    _lblCanliDurum.Appearance.ForeColor = TemaPaleti.Altin;
                    break;
                default:
                    _otomatikKurTimer.Stop();
                    _lblCanliDurum.Text = "⏸ MANUEL  ";
                    _lblCanliDurum.Appearance.ForeColor = TemaPaleti.MetinSoluk;
                    break;
            }
        }

        private void SayfaEkle(Control kontrol)
        {
            var page = new NavigationPage { Dock = DockStyle.Fill };
            page.Controls.Add(kontrol);
            _navFrame.Pages.Add(page);
        }

        private async Task IlkAcilisKurYukleAsync()
        {
            await KurlariCanliGuncelleAsync(kullaniciTetikledi: false);
        }

        private async Task KurlariCanliGuncelleAsync(bool kullaniciTetikledi)
        {
            if (_kurCekiliyor) return;
            _kurCekiliyor = true;
            try
            {
                var sonuc = await _kurServisi.CanliKurlariGuncelleAsync();
                if (sonuc.UsdSatis > 0) _sonUsd = sonuc.UsdSatis;
                if (sonuc.EurSatis > 0) _sonEur = sonuc.EurSatis;
                if (sonuc.GumusSatis > 0) _sonGumus = sonuc.GumusSatis;
                if (sonuc.OnsUsd > 0) _sonOns = sonuc.OnsUsd;

                // Geri sayımı sıfırla ve değişen kartları 1.8 sn parlatıp yumuşakça normal altın çerçeveye döndür
                _kalanSaniye = _cmbYenilemeHizi.SelectedIndex == 0 ? 5 : (_cmbYenilemeHizi.SelectedIndex == 1 ? 10 : 30);
                _alarmServisi.AlarmlariKontrolEt(_db.TumAltinUrunleriniGetir(), _aktifKullanici.AdSoyad, _aktifKullanici.Rol);
                TumEkranlariYenile(sonuc.SonDegisimFarklari);
                TickerGuncelle(sonuc.PiyasaSaatEtiketi);
                if (sonuc.SonDegisimFarklari.Count > 0)
                {
                    _flashSifirlaTimer.Stop();
                    _flashSifirlaTimer.Start();
                }

                if (kullaniciTetikledi)
                {
                    BildirimGoster(sonuc.CanliApidenMi ? "Canlı Piyasa Senkronize" : "Simülasyon Güncellemesi", sonuc.BilgiMesaji);
                }
                else if (sonuc.SonDegisimFarklari.TryGetValue("GRAM", out decimal gramDelta) && Math.Abs(gramDelta) >= 2m)
                {
                    BildirimGoster("Anlık Kur Hareketi", $"Gram Altın {(gramDelta > 0 ? "+" : "")}{gramDelta:N2} ₺ değişti — vitrin ve POS güncellendi.");
                }
            }
            catch (Exception ex)
            {
                if (kullaniciTetikledi) BildirimGoster("Kur Güncelleme Uyarısı", ex.Message);
            }
            finally
            {
                _kurCekiliyor = false;
            }
        }

        private void SimulasyonUygulaVeYenile()
        {
            var sonuc = _kurServisi.PiyasaSimulasyonuUygula();
            TumEkranlariYenile(sonuc.SonDegisimFarklari);
            TickerGuncelle(sonuc.PiyasaSaatEtiketi);
            BildirimGoster("Anlık Piyasa Tiki", sonuc.BilgiMesaji);
        }

        private void TumEkranlariYenile(Dictionary<string, decimal> farklar = null)
        {
            // Sadece aktif sekmeyi tazeleyerek 0 titreme ve anlık geçiş performansı sağla!
            AktifEkraniYenile(farklar, grafikleriCiz: farklar == null);
        }

        private void AktifEkraniYenile(Dictionary<string, decimal> farklar, bool grafikleriCiz)
        {
            var urunler = _db.TumAltinUrunleriniGetir();
            _sidebar.KritikStokRozetiniGuncelle(urunler.Count(u => u.StokKritikMi));
            _sidebar.AktifAlarmSayisiniGuncelle(_db.KurAlarmlariniGetir().Count(a => a.Aktif));

            switch (_navFrame.SelectedPageIndex)
            {
                case 0: _dashboardView.VerileriYenile(farklar, grafikleriCiz); break;
                case 1: _satisView.VerileriYenile(); break;
                case 2: _aiView.VerileriYenile(); break;
                case 3: _stokView.VerileriYenile(); break;
                case 4: _gecmisView.VerileriYenile(); break;
            }

            if (_musteriEkrani != null && !_musteriEkrani.IsDisposed && _musteriEkrani.Visible)
                _musteriEkrani.KurlariGuncelle(urunler, _sonUsd, _sonEur, _sonGumus, farklar);
        }

        private void TickerGuncelle(string saat)
        {
            var urunler = _db.TumAltinUrunleriniGetir();
            var has = urunler.FirstOrDefault(u => u.Kod == "HAS");
            var gram = urunler.FirstOrDefault(u => u.Kod == "GRAM");
            var ceyrek = urunler.FirstOrDefault(u => u.Kod == "CEYREK");
            var bilezik = urunler.FirstOrDefault(u => u.Kod == "BILEZIK22");

            string onsMetin = _sonOns > 0 ? $"ONS: ${_sonOns:N1}  •  " : "";
            _lblCanliTicker.Text =
                $"HAS: {has?.SatisFiyati:N2} ₺  •  GRAM: {gram?.SatisFiyati:N2} ₺  •  " +
                $"ÇEYREK: {ceyrek?.SatisFiyati:N0} ₺  •  22K: {bilezik?.SatisFiyati:N2} ₺  |  " +
                $"{onsMetin}USD: {_sonUsd:N2} ₺  •  EUR: {_sonEur:N2} ₺  •  GÜMÜŞ: {_sonGumus:N2} ₺  ({saat})";
        }

        private void BildirimGoster(string baslik, string mesaj)
        {
            if (IsDisposed || !IsHandleCreated) return;
            _alertControl.Show(this, baslik, mesaj);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _otomatikKurTimer?.Stop();
                _otomatikKurTimer?.Dispose();
                _geriSayimTimer?.Stop();
                _geriSayimTimer?.Dispose();
                _flashSifirlaTimer?.Stop();
                _flashSifirlaTimer?.Dispose();
                _musteriEkrani?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
