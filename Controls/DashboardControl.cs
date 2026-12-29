using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Services;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;

namespace AureliaAI_Kuyumculuk.Controls
{
    /// <summary>
    /// Keklik Kuyumculuk Lüks Canlı Vitrin Panosu (DPI-Uyarlı, Sıfır Taşma):
    /// 5x2 Fotoğraflı Lüks Altın Vitrin Kartları + Has Kasa KPI + DevExpress ChartControl (SplineArea & Doughnut) + AI Brifing.
    /// </summary>
    public sealed class DashboardControl : XtraUserControl
    {
        private readonly IVeritabaniServisi _db;
        private readonly IYapayZekaServisi _ai;
        private readonly bool _yoneticiYetkili;

        public event Action CanliKurGuncelleIstendi;
        public event Action SimulasyonGuncelleIstendi;
        public event Action HizliSatisaGitIstendi;
        public event Action ZRaporuIstendi;

        private LabelControl _lblAiBrifing;
        private LabelControl _lblKpiCiro, _lblKpiKar, _lblKpiHasStok, _lblKpiKritik;
        private LabelControl _lblKpiHasAlt;
        private LabelControl _lblTrendOzet;
        private PictureBox _pbSeciliAltin;
        private TableLayoutPanel _vitrinGrid;
        private readonly List<AltinVitrinKarti> _vitrinKartlari = new List<AltinVitrinKarti>();
        private ChartControl _chartFiyat;
        private ChartControl _chartDagilim;

        private string _seciliAltinKodu = "GRAM";
        private Dictionary<string, decimal> _sonFarklar = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        public DashboardControl(IVeritabaniServisi db, IYapayZekaServisi ai, bool yoneticiYetkili = true)
        {
            _db = db;
            _ai = ai;
            _yoneticiYetkili = yoneticiYetkili;
            Dock = DockStyle.Fill;
            BackColor = TemaPaleti.ArkaPlan;
            ArayuzOlustur();
            VerileriYenile();
        }

        private void ArayuzOlustur()
        {
            var arkaPlan = new LuksArkaPlanPanel { Dock = DockStyle.Fill };

            var anaTablo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(TemaPaleti.S(16), TemaPaleti.S(10), TemaPaleti.S(16), TemaPaleti.S(14)),
                BackColor = Color.Transparent
            };
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(58)));  // AI Brifing + Aksiyon
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(96)));  // 4 Lüks KPI Kartı
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(258))); // 5x2 Fotoğraflı Altın Vitrini
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));                // Çift DevExpress ChartControl

            // 1) Üst AI Brifing & Hızlı Aksiyon Barı
            var brifingKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14), TemaPaleti.S(8), TemaPaleti.S(14), TemaPaleti.S(8)));
            brifingKart.Dock = DockStyle.Fill;
            brifingKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var butonAkis = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = TemaPaleti.S(548),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, TemaPaleti.S(2), 0, 0),
                BackColor = Color.Transparent
            };

            var btnHizliSatis = TemaPaleti.AltinButonOlustur("Hızlı Satış / Fiş", 142, 34);
            btnHizliSatis.Margin = new Padding(TemaPaleti.S(6), 0, 0, 0);
            btnHizliSatis.Click += (_, _) => HizliSatisaGitIstendi?.Invoke();

            var btnZRapor = TemaPaleti.IkincilButonOlustur(_yoneticiYetkili ? "Gün Sonu Z-Raporu" : "Z-Raporu (Yönetici)", TemaPaleti.Altin, 146, 34);
            btnZRapor.Margin = new Padding(TemaPaleti.S(6), 0, 0, 0);
            btnZRapor.Enabled = _yoneticiYetkili;
            btnZRapor.Click += (_, _) => ZRaporuIstendi?.Invoke();

            var btnCanliKur = TemaPaleti.IkincilButonOlustur("Canlı Kuru Çek", TemaPaleti.Yesil, 128, 34);
            btnCanliKur.Margin = new Padding(TemaPaleti.S(6), 0, 0, 0);
            btnCanliKur.Click += (_, _) => CanliKurGuncelleIstendi?.Invoke();

            var btnSimule = TemaPaleti.IkincilButonOlustur("Piyasa Tiki", TemaPaleti.MetinSoluk, 102, 34);
            btnSimule.Click += (_, _) => SimulasyonGuncelleIstendi?.Invoke();

            butonAkis.Controls.Add(btnHizliSatis);
            butonAkis.Controls.Add(btnZRapor);
            butonAkis.Controls.Add(btnCanliKur);
            butonAkis.Controls.Add(btnSimule);
            brifingKart.Controls.Add(butonAkis);

            _lblAiBrifing = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Padding = new Padding(TemaPaleti.S(6), 0, TemaPaleti.S(10), 0)
            };
            _lblAiBrifing.Appearance.Font = new Font("Segoe UI Semibold", 9.0f);
            _lblAiBrifing.Appearance.ForeColor = TemaPaleti.MetinAna;
            _lblAiBrifing.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _lblAiBrifing.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            _lblAiBrifing.Appearance.Options.UseFont = true;
            _lblAiBrifing.Appearance.Options.UseForeColor = true;
            _lblAiBrifing.Appearance.Options.UseTextOptions = true;
            brifingKart.Controls.Add(_lblAiBrifing);
            _lblAiBrifing.BringToFront();
            anaTablo.Controls.Add(brifingKart, 0, 0);

            // 2) 4 Ferah KPI Kartı
            var kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, TemaPaleti.S(8)),
                BackColor = Color.Transparent
            };
            for (int i = 0; i < 4; i++) kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            kpiGrid.Controls.Add(KpiKartiOlustur("BUGÜNKÜ SATIŞ CİROSU", "Kasa giriş toplamı", TemaPaleti.Altin, out _lblKpiCiro, out _), 0, 0);
            kpiGrid.Controls.Add(KpiKartiOlustur("TAHMİNİ GÜNLÜK KÂR", "İşçilik + kur makası", TemaPaleti.Yesil, out _lblKpiKar, out _), 1, 0);
            kpiGrid.Controls.Add(KpiKartiOlustur("KASA HAS ALTIN DEĞERİ", "Has karşılığı hesaplanıyor", TemaPaleti.Mavi, out _lblKpiHasStok, out _lblKpiHasAlt), 2, 0);
            kpiGrid.Controls.Add(KpiKartiOlustur("KRİTİK STOK DURUMU", "Minimum eşik kontrolü", TemaPaleti.Kirmizi, out _lblKpiKritik, out _), 3, 0);
            anaTablo.Controls.Add(kpiGrid, 0, 1);

            // 3) 5x2 FOTOĞRAFLI CANLI ALTIN VİTRİNİ (Sıfır Taşma!)
            var kurKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            kurKart.Dock = DockStyle.Fill;
            kurKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var kurBaslik = TemaPaleti.BaslikEtiketi("CANLI ALTIN VİTRİNİ & ANLIK KURLAR   (Grafik analizi için herhangi bir altın kartına tıklayın)", 9.6f);
            kurBaslik.Dock = DockStyle.Top;
            kurBaslik.Height = TemaPaleti.S(26);
            kurKart.Controls.Add(kurBaslik);

            _vitrinGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 2,
                BackColor = Color.Transparent,
                Padding = new Padding(0, TemaPaleti.S(4), 0, 0)
            };
            for (int c = 0; c < 5; c++) _vitrinGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            for (int r = 0; r < 2; r++) _vitrinGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            for (int i = 0; i < 10; i++)
            {
                var kart = new AltinVitrinKarti { Dock = DockStyle.Fill };
                kart.KartaTiklandi += kod =>
                {
                    _seciliAltinKodu = kod;
                    VerileriYenile();
                };
                _vitrinKartlari.Add(kart);
                _vitrinGrid.Controls.Add(kart, i % 5, i / 5);
            }

            kurKart.Controls.Add(_vitrinGrid);
            _vitrinGrid.BringToFront();
            anaTablo.Controls.Add(kurKart, 0, 2);

            // 4) Alt Çift DevExpress ChartControl
            var grafikGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            grafikGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            grafikGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));

            var solGrafikKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            solGrafikKart.Dock = DockStyle.Fill;
            solGrafikKart.Margin = new Padding(0, 0, TemaPaleti.S(10), 0);

            var trendHeader = new Panel { Dock = DockStyle.Top, Height = TemaPaleti.S(46), BackColor = Color.Transparent };
            _pbSeciliAltin = new PictureBox
            {
                Dock = DockStyle.Left,
                Width = TemaPaleti.S(44),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            trendHeader.Controls.Add(_pbSeciliAltin);

            _lblTrendOzet = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Padding = new Padding(TemaPaleti.S(10), 0, 0, 0)
            };
            _lblTrendOzet.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
            _lblTrendOzet.Appearance.ForeColor = TemaPaleti.Altin;
            _lblTrendOzet.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _lblTrendOzet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _lblTrendOzet.Appearance.Options.UseFont = true;
            _lblTrendOzet.Appearance.Options.UseForeColor = true;
            _lblTrendOzet.Appearance.Options.UseTextOptions = true;
            trendHeader.Controls.Add(_lblTrendOzet);
            _lblTrendOzet.BringToFront();
            solGrafikKart.Controls.Add(trendHeader);

            _chartFiyat = new ChartControl { Dock = DockStyle.Fill, BackColor = Color.FromArgb(19, 20, 27) };
            _chartFiyat.BorderOptions.Visibility = DefaultBoolean.False;
            _chartFiyat.Legend.Visibility = DefaultBoolean.False;
            solGrafikKart.Controls.Add(_chartFiyat);
            _chartFiyat.BringToFront();
            grafikGrid.Controls.Add(solGrafikKart, 0, 0);

            var sagGrafikKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            sagGrafikKart.Dock = DockStyle.Fill;

            var dagilimBaslik = TemaPaleti.BaslikEtiketi("SATIŞ DAĞILIMI (ALTIN TÜRÜNE GÖRE)", 9.4f);
            dagilimBaslik.Dock = DockStyle.Top;
            dagilimBaslik.Height = TemaPaleti.S(28);
            sagGrafikKart.Controls.Add(dagilimBaslik);

            _chartDagilim = new ChartControl { Dock = DockStyle.Fill, BackColor = Color.FromArgb(19, 20, 27) };
            _chartDagilim.BorderOptions.Visibility = DefaultBoolean.False;
            sagGrafikKart.Controls.Add(_chartDagilim);
            _chartDagilim.BringToFront();
            grafikGrid.Controls.Add(sagGrafikKart, 1, 0);

            anaTablo.Controls.Add(grafikGrid, 0, 3);
            arkaPlan.Controls.Add(anaTablo);
            Controls.Add(arkaPlan);
        }

        private static LuksKartPanel KpiKartiOlustur(string baslik, string altYazi, Color vurgu, out LabelControl degerEtiketi, out LabelControl altEtiket)
        {
            var kart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14), TemaPaleti.S(10), TemaPaleti.S(14), TemaPaleti.S(8)), ustVurgu: true, vurguRengi: vurgu);
            kart.Dock = DockStyle.Fill;
            kart.Margin = new Padding(0, 0, TemaPaleti.S(8), 0);

            var ic = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
            ic.RowStyles.Add(new RowStyle(SizeType.Percent, 28));
            ic.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
            ic.RowStyles.Add(new RowStyle(SizeType.Percent, 26));

            var lblBaslik = new LabelControl { Text = baslik, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 7.8f);
            lblBaslik.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            lblBaslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            lblBaslik.Appearance.Options.UseFont = true;
            lblBaslik.Appearance.Options.UseForeColor = true;
            lblBaslik.Appearance.Options.UseTextOptions = true;
            ic.Controls.Add(lblBaslik, 0, 0);

            degerEtiketi = new LabelControl { Text = "-", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            degerEtiketi.Appearance.Font = new Font("Georgia", 15.0f, FontStyle.Bold);
            degerEtiketi.Appearance.ForeColor = TemaPaleti.MetinAna;
            degerEtiketi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            degerEtiketi.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            degerEtiketi.Appearance.Options.UseFont = true;
            degerEtiketi.Appearance.Options.UseForeColor = true;
            degerEtiketi.Appearance.Options.UseTextOptions = true;
            ic.Controls.Add(degerEtiketi, 0, 1);

            altEtiket = new LabelControl { Text = altYazi, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            altEtiket.Appearance.Font = new Font("Segoe UI", 7.6f);
            altEtiket.Appearance.ForeColor = vurgu;
            altEtiket.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            altEtiket.Appearance.Options.UseFont = true;
            altEtiket.Appearance.Options.UseForeColor = true;
            altEtiket.Appearance.Options.UseTextOptions = true;
            ic.Controls.Add(altEtiket, 0, 2);

            kart.Controls.Add(ic);
            return kart;
        }

        public void VerileriYenile(Dictionary<string, decimal> anlikFarklar = null, bool grafikleriCiz = true)
        {
            if (anlikFarklar != null) _sonFarklar = anlikFarklar;

            var urunler = _db.TumAltinUrunleriniGetir();
            var ozet = _db.GunlukOzetGetir();
            decimal toplamHasGram = urunler.Sum(u => u.StokHasGram);

            _lblAiBrifing.Text = "AI PİYASA ÖZETİ:  " + _ai.GunlukPiyasaBrifingiOlustur();
            _lblKpiCiro.Text = $"{ozet.BugunkuSatisCirosu:N2} ₺";
            _lblKpiKar.Text = _yoneticiYetkili ? $"{ozet.TahminiKar:N2} ₺" : "Yetki: Yönetici";
            _lblKpiHasStok.Text = $"{ozet.ToplamStokDegeri:N0} ₺";
            _lblKpiHasAlt.Text = $"Net Has Kasa: {toplamHasGram:N2} gr (24K)";
            _lblKpiKritik.Text = ozet.KritikStokSayisi > 0 ? $"{ozet.KritikStokSayisi} Ürün Kritik" : "Tümü Güvenli";
            _lblKpiKritik.Appearance.ForeColor = ozet.KritikStokSayisi > 0 ? TemaPaleti.Kirmizi : TemaPaleti.Yesil;

            for (int i = 0; i < _vitrinKartlari.Count; i++)
            {
                if (i < urunler.Count)
                {
                    var u = urunler[i];
                    _sonFarklar.TryGetValue(u.Kod, out decimal fark);
                    _vitrinKartlari[i].Visible = true;
                    _vitrinKartlari[i].Guncelle(u, string.Equals(u.Kod, _seciliAltinKodu, StringComparison.OrdinalIgnoreCase), fark);
                }
                else
                {
                    _vitrinKartlari[i].Visible = false;
                }
            }

            if (grafikleriCiz)
            {
                FiyatGrafiginiCiz(_seciliAltinKodu);
                DagilimGrafiginiCiz();
            }
        }

        public void SadeceFlashTemizle()
        {
            _sonFarklar = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var urunler = _db.TumAltinUrunleriniGetir();
            for (int i = 0; i < _vitrinKartlari.Count && i < urunler.Count; i++)
            {
                _vitrinKartlari[i].Guncelle(urunler[i], string.Equals(urunler[i].Kod, _seciliAltinKodu, StringComparison.OrdinalIgnoreCase), 0m);
            }
        }

        private void FiyatGrafiginiCiz(string altinKodu)
        {
            var gecmis = _db.KurGecmisiniGetir(altinKodu, 26);
            var trend = _ai.TrendAnaliziYap(altinKodu);

            _pbSeciliAltin.Image = AltinGorselDeposu.AltinGorseliGetir(altinKodu, TemaPaleti.S(42));
            _lblTrendOzet.Text = $"{trend.AltinAdi.ToUpper()} CANLI TRENDİ  •  AI Sinyali: {trend.Sinyal} (Güven %{trend.GuvenYuzdesi})\nGüncel: {trend.GuncelFiyat:N2} ₺   |   SMA(5): {trend.HareketliOrtalama:N2} ₺   |   AI Kısa Vade Öngörü: {trend.TahminiSonrakiFiyat:N2} ₺";

            _chartFiyat.Series.Clear();
            var seri = new Series(trend.AltinAdi, ViewType.SplineArea)
            {
                ArgumentScaleType = ScaleType.Qualitative
            };
            for (int i = 0; i < gecmis.Count; i++)
            {
                var k = gecmis[i];
                string etiket = $"{k.KayitZamani:dd.MM HH:mm}#{i + 1}";
                seri.Points.Add(new SeriesPoint(k.KayitZamani.ToString("dd.MM HH:mm") + (i > 0 && gecmis[i - 1].KayitZamani.ToString("dd.MM HH:mm") == k.KayitZamani.ToString("dd.MM HH:mm") ? $" ({i})" : ""), (double)k.SatisFiyati));
            }

            var view = (SplineAreaSeriesView)seri.View;
            view.Color = Color.FromArgb(120, TemaPaleti.Altin);
            view.Border.Color = TemaPaleti.AltinParlak;
            view.Border.Thickness = 2;
            view.MarkerVisibility = DefaultBoolean.True;
            view.MarkerOptions.Size = 6;
            seri.CrosshairLabelPattern = "{A}\nSatış: {V:N2} ₺";
            _chartFiyat.Series.Add(seri);

            if (_chartFiyat.Diagram is XYDiagram diag)
            {
                diag.DefaultPane.BackColor = Color.FromArgb(16, 17, 23);
                diag.DefaultPane.BorderColor = TemaPaleti.Kenarlik;
                diag.AxisX.Label.TextColor = TemaPaleti.MetinSoluk;
                diag.AxisX.Label.Angle = -22;
                diag.AxisX.Label.ResolveOverlappingOptions.AllowHide = true;
                diag.AxisY.Label.TextColor = TemaPaleti.MetinSoluk;
                diag.AxisY.Label.TextPattern = "{V:N0} ₺";
                diag.AxisY.WholeRange.AlwaysShowZeroLevel = false;
                diag.AxisY.GridLines.Color = Color.FromArgb(38, 41, 52);
            }
        }

        private void DagilimGrafiginiCiz()
        {
            var dagilim = _db.SatisDagiliminiGetir();
            _chartDagilim.Series.Clear();

            var seri = new Series("Satışlar", ViewType.Doughnut);
            foreach (var d in dagilim)
                seri.Points.Add(new SeriesPoint(d.AltinAdi, (double)d.ToplamTutar));

            if (dagilim.Count == 0)
                seri.Points.Add(new SeriesPoint("Henüz Satış Yok", 1));

            seri.LabelsVisibility = DefaultBoolean.True;
            seri.Label.TextPattern = "{VP:P0}";
            seri.Label.TextColor = Color.White;
            seri.Label.BackColor = Color.FromArgb(24, 26, 36);
            seri.Label.Border.Color = TemaPaleti.AltinKoyu;
            seri.Label.Font = new Font("Segoe UI Semibold", 8.5f);
            seri.LegendTextPattern = "{A} ({V:N0} ₺)";

            _chartDagilim.Series.Add(seri);
            _chartDagilim.Legend.Visibility = DefaultBoolean.True;
            _chartDagilim.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            _chartDagilim.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            _chartDagilim.Legend.BackColor = Color.FromArgb(19, 20, 27);
            _chartDagilim.Legend.TextColor = TemaPaleti.MetinSoluk;
            _chartDagilim.Legend.Border.Visibility = DefaultBoolean.False;
        }
    }
}
