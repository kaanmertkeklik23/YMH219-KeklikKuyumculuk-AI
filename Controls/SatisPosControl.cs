using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Services;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AureliaAI_Kuyumculuk.Controls
{
    /// <summary>
    /// DPI-Uyarlı Fotoğraflı Hızlı Satış / Bozdurma POS + AI Akıllı Sepet + Canlı Kâr Koruma + Has Karşılığı + MASAK Eşik Uyarısı.
    /// </summary>
    public sealed class SatisPosControl : XtraUserControl
    {
        private readonly IVeritabaniServisi _db;
        private readonly IYapayZekaServisi _ai;
        private readonly FisYazdirmaServisi _fisServisi;

        public event Action<Satis> SatisTamamlandi;

        private RadioGroup _rgIslemTuru;
        private TextEdit _txtAiSepet;
        private LookUpEdit _lueMusteri;
        private LookUpEdit _lueAltin;
        private PictureBox _pbSeciliAltin;
        private TableLayoutPanel _vitrinGrid;
        private SpinEdit _spMiktar;
        private SpinEdit _spIscilik;
        private ComboBoxEdit _cmbIscilikMod;
        private LabelControl _lblHesapOnizleme;
        private LabelControl _lblBirimEtiket;

        private LuksKartPanel _pnlKarKoruma;
        private LabelControl _lblKarKorumaMesaj;

        private GridControl _gridSepet;
        private GridView _viewSepet;
        private readonly BindingList<SatisKalemi> _sepet = new BindingList<SatisKalemi>();

        private ComboBoxEdit _cmbOdeme;
        private SpinEdit _spIndirim;
        private TextEdit _txtAciklama;
        private LabelControl _lblAraToplam, _lblIscilikToplam, _lblTahminiNetKar, _lblGenelToplam;

        private List<AltinUrunu> _urunler = new List<AltinUrunu>();
        private Satis _sonKesilenSatis;
        public string AktifKasiyerAdi { get; set; } = "Kaan Mert KEKLİK";

        public SatisPosControl(IVeritabaniServisi db, IYapayZekaServisi ai, FisYazdirmaServisi fisServisi)
        {
            _db = db;
            _ai = ai;
            _fisServisi = fisServisi;
            Dock = DockStyle.Fill;
            BackColor = TemaPaleti.ArkaPlan;

            ArayuzOlustur();
            VerileriYenile();
        }

        private void ArayuzOlustur()
        {
            var arkaPlan = new LuksArkaPlanPanel { Dock = DockStyle.Fill };

            var ana = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(TemaPaleti.S(16), TemaPaleti.S(10), TemaPaleti.S(16), TemaPaleti.S(14)),
                BackColor = Color.Transparent
            };
            ana.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(74)));
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // 1) Üst İşlem Türü & AI Akıllı Sepet
            var ustKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(12), TemaPaleti.S(12), TemaPaleti.S(12)));
            ustKart.Dock = DockStyle.Fill;
            ustKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var ustAkis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.Transparent };
            ustAkis.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(300)));
            ustAkis.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(124)));
            ustAkis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ustAkis.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(140)));

            _rgIslemTuru = new RadioGroup { Dock = DockStyle.Fill };
            _rgIslemTuru.Properties.Columns = 2;
            _rgIslemTuru.Properties.Items.Add(new RadioGroupItem(IslemTuru.Satis, "SATIŞ (Çıkış)"));
            _rgIslemTuru.Properties.Items.Add(new RadioGroupItem(IslemTuru.Bozdurma, "BOZDURMA"));
            _rgIslemTuru.SelectedIndex = 0;
            _rgIslemTuru.Properties.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
            _rgIslemTuru.Properties.Appearance.ForeColor = TemaPaleti.Altin;
            _rgIslemTuru.Properties.Appearance.Options.UseFont = true;
            _rgIslemTuru.Properties.Appearance.Options.UseForeColor = true;
            _rgIslemTuru.SelectedIndexChanged += (_, _) => IslemTuruDegisti();
            ustAkis.Controls.Add(_rgIslemTuru, 0, 0);

            var lblAi = TemaPaleti.BaslikEtiketi("AI Akıllı Sepet:", 9.0f);
            lblAi.Dock = DockStyle.Fill;
            lblAi.AutoSizeMode = LabelAutoSizeMode.None;
            lblAi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            lblAi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            lblAi.Padding = new Padding(0, 0, TemaPaleti.S(6), 0);
            lblAi.Appearance.Options.UseTextOptions = true;
            ustAkis.Controls.Add(lblAi, 1, 0);

            _txtAiSepet = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(TemaPaleti.S(4), TemaPaleti.S(5), TemaPaleti.S(8), TemaPaleti.S(5)) };
            _txtAiSepet.Properties.NullValuePrompt = "Örn: 2 çeyrek ve 14.5 gram 22 ayar bilezik %5 işçilik ekle";
            _txtAiSepet.Properties.Appearance.Font = new Font("Segoe UI", 9.0f);
            _txtAiSepet.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AiSepeteEkle();
                }
            };
            ustAkis.Controls.Add(_txtAiSepet, 2, 0);

            var btnAiEkle = TemaPaleti.AltinButonOlustur("AI ile Ekle", 132, 34);
            btnAiEkle.Dock = DockStyle.Fill;
            btnAiEkle.Margin = new Padding(0, TemaPaleti.S(3), 0, TemaPaleti.S(3));
            btnAiEkle.Click += (_, _) => AiSepeteEkle();
            ustAkis.Controls.Add(btnAiEkle, 3, 0);

            ustKart.Controls.Add(ustAkis);
            ana.Controls.Add(ustKart, 0, 0);

            // 2) Canlı Kâr Koruma / MASAK Uyarı Bandı
            _pnlKarKoruma = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(6), TemaPaleti.S(12), TemaPaleti.S(6)), ustVurgu: true, vurguRengi: TemaPaleti.Kirmizi);
            _pnlKarKoruma.Dock = DockStyle.Fill;
            _pnlKarKoruma.Height = TemaPaleti.S(46);
            _pnlKarKoruma.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));
            _pnlKarKoruma.Visible = false;

            var btnKurUygula = TemaPaleti.AltinButonOlustur("Güncel Kuru Sepete Uygula", 215, 30);
            btnKurUygula.Dock = DockStyle.Right;
            btnKurUygula.Click += (_, _) => SepetiGuncelKuraYenile();
            _pnlKarKoruma.Controls.Add(btnKurUygula);

            _lblKarKorumaMesaj = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _lblKarKorumaMesaj.Appearance.Font = new Font("Segoe UI Semibold", 9.0f);
            _lblKarKorumaMesaj.Appearance.ForeColor = Color.FromArgb(255, 200, 125);
            _lblKarKorumaMesaj.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            _lblKarKorumaMesaj.Appearance.Options.UseFont = true;
            _lblKarKorumaMesaj.Appearance.Options.UseForeColor = true;
            _lblKarKorumaMesaj.Appearance.Options.UseTextOptions = true;
            _pnlKarKoruma.Controls.Add(_lblKarKorumaMesaj);
            _lblKarKorumaMesaj.BringToFront();
            ana.Controls.Add(_pnlKarKoruma, 0, 1);

            // 3) Ana Gövde: Sol Fotoğraflı Ürün Seçici (%44) + Sağ Sepet & Ödeme (%56)
            var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));

            var solKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14)));
            solKart.Dock = DockStyle.Fill;
            solKart.Margin = new Padding(0, 0, TemaPaleti.S(10), 0);

            var solStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = Color.Transparent };
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(26)));  // Başlık
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(148))); // 5x2 Fotoğraflı Seçici
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(20)));  // Müşteri etiket
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(34)));  // Müşteri LookUp
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(72)));  // Seçili Fotoğraf + LookUp
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(96)));  // Miktar + Profesyonel İşçilik & Presetler
            solStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));                // Lüks Hesap Önizleme
            solStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(46)));  // Sepete Ekle

            solStack.Controls.Add(TemaPaleti.BaslikEtiketi("HIZLI FOTOĞRAFLI ALTIN SEÇİCİ", 9.6f), 0, 0);

            _vitrinGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 2,
                BackColor = Color.FromArgb(16, 17, 23),
                Padding = new Padding(TemaPaleti.S(4)),
                Margin = new Padding(0, TemaPaleti.S(4), 0, TemaPaleti.S(6))
            };
            for (int c = 0; c < 5; c++) _vitrinGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            for (int r = 0; r < 2; r++) _vitrinGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            solStack.Controls.Add(_vitrinGrid, 0, 1);

            solStack.Controls.Add(KucukEtiket("Müşteri Seçimi"), 0, 2);
            _lueMusteri = new LookUpEdit { Dock = DockStyle.Fill };
            _lueMusteri.Properties.DisplayMember = "AdSoyad";
            _lueMusteri.Properties.ValueMember = "Id";
            _lueMusteri.Properties.Columns.Add(new LookUpColumnInfo("AdSoyad", "Müşteri Adı"));
            _lueMusteri.Properties.Columns.Add(new LookUpColumnInfo("Telefon", "Telefon"));
            solStack.Controls.Add(_lueMusteri, 0, 3);

            var seciliSatir = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, TemaPaleti.S(6), 0, TemaPaleti.S(2)) };
            seciliSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(74)));
            seciliSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            seciliSatir.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(22)));
            seciliSatir.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _pbSeciliAltin = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
            seciliSatir.Controls.Add(_pbSeciliAltin, 0, 0);
            seciliSatir.SetRowSpan(_pbSeciliAltin, 2);

            seciliSatir.Controls.Add(KucukEtiket("Seçili Altın Türü (Anlık Piyasa Kuru)"), 1, 0);
            _lueAltin = new LookUpEdit { Dock = DockStyle.Fill };
            _lueAltin.Properties.DisplayMember = "Ad";
            _lueAltin.Properties.ValueMember = "Kod";
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Altın Türü", 155));
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("SatisFiyati", "Satış (₺)", 85));
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("AlisFiyati", "Alış (₺)", 85));
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("StokMiktari", "Stok", 55));
            _lueAltin.EditValueChanged += (_, _) => UrunSecimiDegisti();
            seciliSatir.Controls.Add(_lueAltin, 1, 1);
            solStack.Controls.Add(seciliSatir, 0, 4);

            var miktarGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, BackColor = Color.Transparent };
            miktarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            miktarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            miktarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            miktarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(20)));
            miktarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(34)));
            miktarGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _lblBirimEtiket = KucukEtiket("Miktar / Gram");
            miktarGrid.Controls.Add(_lblBirimEtiket, 0, 0);
            miktarGrid.Controls.Add(KucukEtiket("İşçilik Tipi"), 1, 0);
            miktarGrid.Controls.Add(KucukEtiket("İşçilik Değeri"), 2, 0);

            _spMiktar = new SpinEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 0, TemaPaleti.S(6), 0) };
            _spMiktar.Properties.MinValue = 0.01m;
            _spMiktar.Properties.MaxValue = 10000m;
            _spMiktar.Value = 1m;
            _spMiktar.EditValueChanged += (_, _) => HesapOnizlemeGuncelle();
            miktarGrid.Controls.Add(_spMiktar, 0, 1);

            _cmbIscilikMod = new ComboBoxEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 0, TemaPaleti.S(6), 0) };
            _cmbIscilikMod.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbIscilikMod.Properties.Items.AddRange(new object[] { "Yüzde (%)", "Sabit (₺)" });
            _cmbIscilikMod.SelectedIndex = 0;
            _cmbIscilikMod.SelectedIndexChanged += (_, _) =>
            {
                bool yuzde = _cmbIscilikMod.SelectedIndex == 0;
                _spIscilik.Properties.MaxValue = yuzde ? 60m : 500000m;
                _spIscilik.Properties.Increment = yuzde ? 0.5m : 50m;
                if (!yuzde && _spIscilik.Value < 50m) _spIscilik.Value = 0m;
                HesapOnizlemeGuncelle();
            };
            miktarGrid.Controls.Add(_cmbIscilikMod, 1, 1);

            _spIscilik = new SpinEdit { Dock = DockStyle.Fill };
            _spIscilik.Properties.MinValue = 0m;
            _spIscilik.Properties.MaxValue = 60m;
            _spIscilik.Properties.Increment = 0.5m;
            _spIscilik.Value = 0m;
            _spIscilik.EditValueChanged += (_, _) => HesapOnizlemeGuncelle();
            miktarGrid.Controls.Add(_spIscilik, 2, 1);

            // Hızlı İşçilik Preset Çipleri (%0, %4 Burma, %6 Bilezik, %12 18K, %15 14K)
            var presetBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Padding = new Padding(0, TemaPaleti.S(4), 0, 0), BackColor = Color.Transparent };
            for (int p = 0; p < 5; p++) presetBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            var presetler = new (string Ad, decimal Deger)[] { ("%0 Yok", 0m), ("%4 Burma", 4m), ("%6 Bilezik", 6m), ("%12 18K", 12m), ("%15 14K", 15m) };
            for (int p = 0; p < presetler.Length; p++)
            {
                decimal val = presetler[p].Deger;
                var pb = TemaPaleti.IkincilButonOlustur(presetler[p].Ad, TemaPaleti.AltinParlak, 70, 26);
                pb.Dock = DockStyle.Fill;
                pb.Margin = new Padding(p == 0 ? 0 : TemaPaleti.S(3), 0, 0, 0);
                pb.Appearance.Font = new Font("Segoe UI Semibold", 7.6f);
                pb.Click += (_, _) =>
                {
                    if (AktifIslemTuru != IslemTuru.Satis) return;
                    _cmbIscilikMod.SelectedIndex = 0;
                    _spIscilik.Value = val;
                    HesapOnizlemeGuncelle();
                };
                presetBar.Controls.Add(pb, p, 0);
            }
            miktarGrid.Controls.Add(presetBar, 0, 2);
            miktarGrid.SetColumnSpan(presetBar, 3);
            solStack.Controls.Add(miktarGrid, 0, 5);

            var onizlemeKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14), TemaPaleti.S(10), TemaPaleti.S(14), TemaPaleti.S(10)), ustVurgu: true, vurguRengi: TemaPaleti.AltinParlak);
            onizlemeKart.Dock = DockStyle.Fill;
            onizlemeKart.Margin = new Padding(0, TemaPaleti.S(8), 0, TemaPaleti.S(8));
            _lblHesapOnizleme = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _lblHesapOnizleme.Appearance.Font = new Font("Georgia", 10.6f, FontStyle.Bold);
            _lblHesapOnizleme.Appearance.ForeColor = TemaPaleti.AltinParlak;
            _lblHesapOnizleme.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _lblHesapOnizleme.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            _lblHesapOnizleme.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            _lblHesapOnizleme.Appearance.Options.UseFont = true;
            _lblHesapOnizleme.Appearance.Options.UseForeColor = true;
            _lblHesapOnizleme.Appearance.Options.UseTextOptions = true;
            onizlemeKart.Controls.Add(_lblHesapOnizleme);
            solStack.Controls.Add(onizlemeKart, 0, 6);

            var btnEkle = TemaPaleti.AltinButonOlustur("＋  SEPETE EKLE", 220, 40);
            btnEkle.Dock = DockStyle.Fill;
            btnEkle.Click += (_, _) => SeciliUrunuSepeteEkle();
            solStack.Controls.Add(btnEkle, 0, 7);

            solKart.Controls.Add(solStack);
            govde.Controls.Add(solKart, 0, 0);

            // SAĞ PANEL: Sepet + Canlı Net Kâr + QR Fiş Kesme
            var sagKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14)));
            sagKart.Dock = DockStyle.Fill;

            var sagStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            sagStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(36)));
            sagStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sagStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(142)));
            sagStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(48)));

            var sepetBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            var lblSepet = TemaPaleti.BaslikEtiketi("AKTİF İŞLEM SEPETİ", 10f);
            lblSepet.Dock = DockStyle.Left;
            sepetBar.Controls.Add(lblSepet);

            var btnTemizle = TemaPaleti.IkincilButonOlustur("Temizle", TemaPaleti.Kirmizi, 96, 30);
            btnTemizle.Dock = DockStyle.Right;
            btnTemizle.Click += (_, _) => { _sepet.Clear(); ToplamlariGuncelle(); };
            sepetBar.Controls.Add(btnTemizle);

            var btnSil = TemaPaleti.IkincilButonOlustur("Satır Sil", TemaPaleti.MetinAna, 92, 30);
            btnSil.Dock = DockStyle.Right;
            btnSil.Click += (_, _) =>
            {
                if (_viewSepet.GetFocusedRow() is SatisKalemi k)
                {
                    _sepet.Remove(k);
                    ToplamlariGuncelle();
                }
            };
            sepetBar.Controls.Add(btnSil);
            sagStack.Controls.Add(sepetBar, 0, 0);

            _gridSepet = new GridControl { Dock = DockStyle.Fill, DataSource = _sepet };
            _viewSepet = new GridView(_gridSepet);
            _gridSepet.MainView = _viewSepet;
            TemaPaleti.GridStilUygula(_viewSepet, 36);
            SepetKolonlariniHazirla();
            sagStack.Controls.Add(_gridSepet, 0, 1);

            var ozetGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, TemaPaleti.S(8), 0, TemaPaleti.S(6)), BackColor = Color.Transparent };
            ozetGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            ozetGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

            var odemeForm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Color.Transparent };
            odemeForm.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(98)));
            odemeForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int r = 0; r < 3; r++) odemeForm.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));

            odemeForm.Controls.Add(KucukEtiket("Ödeme:"), 0, 0);
            _cmbOdeme = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbOdeme.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbOdeme.Properties.Items.AddRange(new object[] { "Nakit", "Kredi Kartı", "Havale / EFT", "Karışık" });
            _cmbOdeme.SelectedIndex = 0;
            odemeForm.Controls.Add(_cmbOdeme, 1, 0);

            odemeForm.Controls.Add(KucukEtiket("İndirim (₺):"), 0, 1);
            _spIndirim = new SpinEdit { Dock = DockStyle.Fill };
            _spIndirim.Properties.MinValue = 0;
            _spIndirim.Properties.MaxValue = 1000000;
            _spIndirim.EditValueChanged += (_, _) => ToplamlariGuncelle();
            odemeForm.Controls.Add(_spIndirim, 1, 1);

            odemeForm.Controls.Add(KucukEtiket("Fiş Notu:"), 0, 2);
            _txtAciklama = new TextEdit { Dock = DockStyle.Fill };
            _txtAciklama.Properties.NullValuePrompt = "İsteğe bağlı not...";
            odemeForm.Controls.Add(_txtAciklama, 1, 2);
            ozetGrid.Controls.Add(odemeForm, 0, 0);

            var tutarKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            tutarKart.Dock = DockStyle.Fill;
            tutarKart.Margin = new Padding(TemaPaleti.S(8), 0, 0, 0);

            var tutarStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            tutarStack.RowStyles.Add(new RowStyle(SizeType.Percent, 22));
            tutarStack.RowStyles.Add(new RowStyle(SizeType.Percent, 22));
            tutarStack.RowStyles.Add(new RowStyle(SizeType.Percent, 24));
            tutarStack.RowStyles.Add(new RowStyle(SizeType.Percent, 32));

            _lblAraToplam = KucukEtiket("Ara Toplam: 0,00 ₺"); _lblAraToplam.Dock = DockStyle.Fill;
            _lblIscilikToplam = KucukEtiket("Toplam İşçilik: 0,00 ₺"); _lblIscilikToplam.Dock = DockStyle.Fill;
            _lblTahminiNetKar = new LabelControl { Text = "Canlı Net Kâr: +0,00 ₺", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _lblTahminiNetKar.Appearance.Font = new Font("Segoe UI Semibold", 8.6f);
            _lblTahminiNetKar.Appearance.ForeColor = TemaPaleti.Yesil;
            _lblTahminiNetKar.Appearance.Options.UseFont = true;
            _lblTahminiNetKar.Appearance.Options.UseForeColor = true;

            _lblGenelToplam = new LabelControl { Text = "GENEL TOPLAM: 0,00 ₺", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _lblGenelToplam.Appearance.Font = new Font("Georgia", 13.5f, FontStyle.Bold);
            _lblGenelToplam.Appearance.ForeColor = TemaPaleti.AltinParlak;
            _lblGenelToplam.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Bottom;
            _lblGenelToplam.Appearance.Options.UseFont = true;
            _lblGenelToplam.Appearance.Options.UseForeColor = true;
            _lblGenelToplam.Appearance.Options.UseTextOptions = true;

            tutarStack.Controls.Add(_lblAraToplam, 0, 0);
            tutarStack.Controls.Add(_lblIscilikToplam, 0, 1);
            tutarStack.Controls.Add(_lblTahminiNetKar, 0, 2);
            tutarStack.Controls.Add(_lblGenelToplam, 0, 3);
            tutarKart.Controls.Add(tutarStack);
            ozetGrid.Controls.Add(tutarKart, 1, 0);
            sagStack.Controls.Add(ozetGrid, 0, 2);

            var altBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, TemaPaleti.S(4), 0, 0), BackColor = Color.Transparent };
            altBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
            altBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

            var btnTamamla = TemaPaleti.AltinButonOlustur("SATIŞI TAMAMLA & LOGOLU QR FİŞ KES", 260, 42);
            btnTamamla.Dock = DockStyle.Fill;
            btnTamamla.Margin = new Padding(0, 0, TemaPaleti.S(8), 0);
            btnTamamla.Click += (_, _) => SatisiTamamlaVeFisKes();
            altBar.Controls.Add(btnTamamla, 0, 0);

            var btnPdf = TemaPaleti.IkincilButonOlustur("Son Fişi PDF Kaydet", TemaPaleti.Altin, 180, 42);
            btnPdf.Dock = DockStyle.Fill;
            btnPdf.Click += (_, _) =>
            {
                if (_sonKesilenSatis == null)
                {
                    XtraMessageBox.Show("Henüz kesilmiş fiş yok. Önce satış tamamlayın veya Geçmiş sekmesinden seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string yol = _fisServisi.PdfOlarakKaydet(_sonKesilenSatis, this);
                if (!string.IsNullOrWhiteSpace(yol))
                    XtraMessageBox.Show($"Fiş PDF olarak kaydedildi:\n{yol}", "PDF Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            altBar.Controls.Add(btnPdf, 1, 0);

            sagStack.Controls.Add(altBar, 0, 3);
            sagKart.Controls.Add(sagStack);
            govde.Controls.Add(sagKart, 1, 0);

            ana.Controls.Add(govde, 0, 2);
            arkaPlan.Controls.Add(ana);
            Controls.Add(arkaPlan);
            TemaPaleti.TumEditorlereLuksStilUygula(this);
        }

        private bool _vitrinOlusturuldu;

        private void VitrinButonlariniDoldur()
        {
            if (_vitrinOlusturuldu) return;
            _vitrinOlusturuldu = true;
            _vitrinGrid.SuspendLayout();
            _vitrinGrid.Controls.Clear();

            for (int i = 0; i < Math.Min(10, _urunler.Count); i++)
            {
                var u = _urunler[i];
                string kod = u.Kod;
                var btn = new SimpleButton
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(TemaPaleti.S(3)),
                    Cursor = Cursors.Hand,
                    Text = KisaAd(kod),
                    Tag = kod
                };
                btn.ImageOptions.Image = AltinGorselDeposu.AltinGorseliGetir(kod, TemaPaleti.S(32));
                btn.ImageOptions.ImageToTextAlignment = ImageAlignToText.TopCenter;
                btn.Appearance.BackColor = Color.FromArgb(24, 27, 36);
                btn.Appearance.BorderColor = Color.FromArgb(88, 72, 36);
                btn.Appearance.ForeColor = TemaPaleti.MetinAna;
                btn.Appearance.Font = new Font("Segoe UI Semibold", 7.6f);
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseBorderColor = true;
                btn.Appearance.Options.UseForeColor = true;
                btn.Appearance.Options.UseFont = true;
                btn.ButtonStyle = BorderStyles.Simple;
                btn.Click += (_, _) =>
                {
                    _lueAltin.EditValue = kod;
                    UrunSecimiDegisti();
                };
                _vitrinGrid.Controls.Add(btn, i % 5, i / 5);
            }
            _vitrinGrid.ResumeLayout();
        }

        private static string KisaAd(string kod) => kod switch
        {
            "HAS" => "24K Has",
            "GRAM" => "Gram",
            "BILEZIK22" => "22K Bilezik",
            "TAKI18" => "18K Takı",
            "TAKI14" => "14K Takı",
            "CEYREK" => "Çeyrek",
            "YARIM" => "Yarım",
            "TAM" => "Tam",
            "CUMHURIYET" => "Ata",
            "RESAT" => "Reşat",
            _ => kod
        };

        private void SepetKolonlariniHazirla()
        {
            _viewSepet.Columns.Clear();
            _viewSepet.Columns.AddVisible("AltinAdi", "Altın Türü");
            var c2 = _viewSepet.Columns.AddVisible("Ayar", "Ayar"); c2.Width = TemaPaleti.S(48);
            var c3 = _viewSepet.Columns.AddVisible("Miktar", "Miktar"); c3.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; c3.DisplayFormat.FormatString = "#,##0.00";
            var c4 = _viewSepet.Columns.AddVisible("Birim", "Birim"); c4.Width = TemaPaleti.S(54);
            var c5 = _viewSepet.Columns.AddVisible("BirimFiyat", "Birim Kur"); c5.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; c5.DisplayFormat.FormatString = "#,##0.00 ₺";
            var c6 = _viewSepet.Columns.AddVisible("IscilikTutari", "İşçilik"); c6.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; c6.DisplayFormat.FormatString = "#,##0.00 ₺";
            var c7 = _viewSepet.Columns.AddVisible("GenelTutar", "Tutar"); c7.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; c7.DisplayFormat.FormatString = "#,##0.00 ₺";
        }

        public void VerileriYenile()
        {
            _urunler = _db.TumAltinUrunleriniGetir();
            var musteriler = _db.MusterileriGetir();

            object seciliMusteri = _lueMusteri.EditValue;
            _lueMusteri.Properties.DataSource = musteriler;
            _lueMusteri.EditValue = seciliMusteri ?? musteriler.FirstOrDefault()?.Id;

            object seciliAltin = _lueAltin.EditValue;
            _lueAltin.Properties.DataSource = _urunler;
            _lueAltin.EditValue = seciliAltin ?? _urunler.FirstOrDefault()?.Kod;

            VitrinButonlariniDoldur();
            UrunSecimiDegisti();
            KarKorumaKontrolEt();
        }

        private void KarKorumaKontrolEt()
        {
            if (_sepet.Count == 0)
            {
                _pnlKarKoruma.Visible = false;
                return;
            }

            decimal toplamFark = 0m;
            bool satisMi = AktifIslemTuru == IslemTuru.Satis;

            foreach (var k in _sepet)
            {
                var guncelUrun = _urunler.FirstOrDefault(u => u.Kod == k.AltinKodu);
                if (guncelUrun == null) continue;
                decimal guncelTutar = satisMi
                    ? guncelUrun.SatisTutariHesapla(k.Miktar, k.IscilikOrani)
                    : guncelUrun.AlisTutariHesapla(k.Miktar);
                toplamFark += (guncelTutar - k.GenelTutar);
            }

            toplamFark = Math.Round(toplamFark, 2);
            decimal genelToplam = _sepet.Sum(k => k.GenelTutar);

            if (Math.Abs(toplamFark) >= 1m)
            {
                _pnlKarKoruma.Visible = true;
                string yon = toplamFark > 0 ? $"+{toplamFark:N2} ₺ YÜKSELDİ (kâr erimesi riski!)" : $"{toplamFark:N2} ₺ GERİLEDİ";
                _lblKarKorumaMesaj.Text = $"CANLI KUR FARKI ALGILANDI! Sepetteki altınların anlık piyasa değeri {yon}";
            }
            else if (genelToplam >= 185_000m)
            {
                _pnlKarKoruma.Visible = true;
                _lblKarKorumaMesaj.Text = $"MASAK BİLGİLENDİRME: İşlem tutarı 185.000 ₺ eşiğini aşıyor ({genelToplam:N2} ₺). Müşteri TC/Vergi No bilgisini doğrulayın.";
            }
            else
            {
                _pnlKarKoruma.Visible = false;
            }
        }

        private void SepetiGuncelKuraYenile()
        {
            bool satisMi = AktifIslemTuru == IslemTuru.Satis;
            foreach (var k in _sepet)
            {
                var u = _urunler.FirstOrDefault(x => x.Kod == k.AltinKodu);
                if (u == null) continue;
                k.BirimFiyat = satisMi ? u.SatisFiyati : u.AlisFiyati;
                k.AraToplam = Math.Round(k.Miktar * k.BirimFiyat, 2);
                k.GenelTutar = satisMi ? u.SatisTutariHesapla(k.Miktar, k.IscilikOrani) : u.AlisTutariHesapla(k.Miktar);
                k.IscilikTutari = Math.Max(0m, Math.Round(k.GenelTutar - k.AraToplam, 2));
            }
            _viewSepet.RefreshData();
            ToplamlariGuncelle();
        }

        private IslemTuru AktifIslemTuru => _rgIslemTuru.EditValue is IslemTuru t ? t : IslemTuru.Satis;
        private AltinUrunu SeciliUrun => _urunler.FirstOrDefault(u => u.Kod == _lueAltin.EditValue?.ToString());

        private void IslemTuruDegisti()
        {
            bool satisMi = AktifIslemTuru == IslemTuru.Satis;
            _spIscilik.Enabled = satisMi;
            if (_cmbIscilikMod != null) _cmbIscilikMod.Enabled = satisMi;
            if (!satisMi) { if (_cmbIscilikMod != null) _cmbIscilikMod.SelectedIndex = 0; _spIscilik.Value = 0m; }
            else if (SeciliUrun != null) { if (_cmbIscilikMod != null) _cmbIscilikMod.SelectedIndex = 0; _spIscilik.Value = SeciliUrun.VarsayilanIscilikOrani; }
            HesapOnizlemeGuncelle();
            ToplamlariGuncelle();
        }

        private void UrunSecimiDegisti()
        {
            var u = SeciliUrun;
            if (u == null) return;
            _pbSeciliAltin.Image = AltinGorselDeposu.AltinGorseliGetir(u.Kod, TemaPaleti.S(68));
            _lblBirimEtiket.Text = u.Birim == "Adet" ? $"Adet (Stok: {u.StokMiktari:N0})" : $"Gram (Stok: {u.StokMiktari:N2} gr)";
            _spIscilik.Value = AktifIslemTuru == IslemTuru.Satis ? u.VarsayilanIscilikOrani : 0m;
            HesapOnizlemeGuncelle();
        }

        private decimal EtkinIscilikYuzdesiHesapla(AltinUrunu u, decimal miktar)
        {
            if (AktifIslemTuru != IslemTuru.Satis || u == null || miktar <= 0m) return 0m;
            if (_cmbIscilikMod == null || _cmbIscilikMod.SelectedIndex == 0)
                return _spIscilik.Value;
            // Sabit TL işçiliği etkin yüzdeye çevir (tüm polimorfik hesaplarla %100 tutarlı!)
            decimal baz = miktar * u.SatisFiyati;
            return baz > 0m ? Math.Round((_spIscilik.Value / baz) * 100m, 4) : 0m;
        }

        private void HesapOnizlemeGuncelle()
        {
            var u = SeciliUrun;
            if (u == null) return;

            decimal miktar = _spMiktar.Value;
            decimal iscilikOran = EtkinIscilikYuzdesiHesapla(u, miktar);
            decimal hasKarsilik = Math.Round(miktar * u.HasAltinKatsayisi, 3);
            try
            {
                if (AktifIslemTuru == IslemTuru.Satis)
                {
                    decimal baz = Math.Round(miktar * u.SatisFiyati, 2);
                    decimal tutar = u.SatisTutariHesapla(miktar, iscilikOran);
                    decimal iscTutar = Math.Max(0m, Math.Round(tutar - baz, 2));
                    decimal tahminiKar = Math.Round(tutar - (miktar * u.AlisFiyati), 2);
                    _lblHesapOnizleme.Text = $"{u.Ad.ToUpper()}  •  {miktar:N2} {u.Birim} × {u.SatisFiyati:N2} ₺\n\n{tutar:N2} ₺\n\nİşçilik: +{iscTutar:N2} ₺ (%{iscilikOran:N1})  •  Has: {hasKarsilik:N3} gr  •  Kâr: +{tahminiKar:N2} ₺";
                }
                else
                {
                    decimal tutar = u.AlisTutariHesapla(miktar);
                    _lblHesapOnizleme.Text = $"BOZDURMA  •  {miktar:N2} {u.Birim} × {u.AlisFiyati:N2} ₺\n\n{tutar:N2} ₺\n\nKasaya Girecek Has Karşılığı: {hasKarsilik:N3} gr";
                }
            }
            catch (Exception ex) { _lblHesapOnizleme.Text = ex.Message; }
        }

        private void SeciliUrunuSepeteEkle()
        {
            var u = SeciliUrun;
            if (u == null) return;
            SepeteUrunEkle(u, _spMiktar.Value, EtkinIscilikYuzdesiHesapla(u, _spMiktar.Value));
        }

        private void AiSepeteEkle()
        {
            var ogeler = _ai.AkilliSepetAyristir(_txtAiSepet.Text);
            if (ogeler.Count == 0)
            {
                XtraMessageBox.Show("Komuttan altın ürünü çıkarılamadı.\nÖrnek: \"2 çeyrek ve 14.5 gram 22 ayar bilezik %5 işçilik\"", "AI Akıllı Sepet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            foreach (var oge in ogeler)
            {
                var u = _urunler.FirstOrDefault(x => x.Kod == oge.AltinKodu);
                if (u != null) SepeteUrunEkle(u, oge.Miktar, AktifIslemTuru == IslemTuru.Satis ? oge.IscilikOrani : 0m);
            }
            _txtAiSepet.Text = string.Empty;
        }

        private void SepeteUrunEkle(AltinUrunu u, decimal miktar, decimal iscilikOrani)
        {
            bool satisMi = AktifIslemTuru == IslemTuru.Satis;
            if (satisMi && miktar > u.StokMiktari)
            {
                XtraMessageBox.Show($"'{u.Ad}' için mevcut stok ({u.StokMiktari:N2} {u.Birim}) yetersiz!", "Stok Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal birimFiyat = satisMi ? u.SatisFiyati : u.AlisFiyati;
            decimal ara = Math.Round(miktar * birimFiyat, 2);
            decimal genel = satisMi ? u.SatisTutariHesapla(miktar, iscilikOrani) : u.AlisTutariHesapla(miktar);
            decimal iscTutar = Math.Max(0m, Math.Round(genel - ara, 2));

            _sepet.Add(new SatisKalemi
            {
                AltinUrunuId = u.Id,
                AltinKodu = u.Kod,
                AltinAdi = u.Ad,
                Ayar = u.Ayar,
                Birim = u.Birim,
                Miktar = miktar,
                BirimFiyat = birimFiyat,
                IscilikOrani = satisMi ? iscilikOrani : 0m,
                IscilikTutari = iscTutar,
                AraToplam = ara,
                GenelTutar = genel,
                Aciklama = satisMi ? u.HesaplamaAciklamasi(miktar, iscilikOrani) : "Bozdurma"
            });

            ToplamlariGuncelle();
        }

        private void ToplamlariGuncelle()
        {
            decimal ara = _sepet.Sum(k => k.AraToplam);
            decimal isc = _sepet.Sum(k => k.IscilikTutari);
            decimal ind = _spIndirim.Value;
            decimal genel = Math.Max(0m, Math.Round(ara + isc - ind, 2));

            decimal netKar = 0m;
            decimal hasGram = 0m;
            foreach (var k in _sepet)
            {
                var u = _urunler.FirstOrDefault(x => x.Kod == k.AltinKodu);
                if (u != null)
                {
                    hasGram += k.Miktar * u.HasAltinKatsayisi;
                    if (AktifIslemTuru == IslemTuru.Satis)
                        netKar += (k.GenelTutar - (k.Miktar * u.AlisFiyati));
                }
            }
            netKar = Math.Round(netKar - ind, 2);

            _lblAraToplam.Text = $"Ara Toplam: {ara:N2} ₺   •   Has: {hasGram:N2} gr";
            _lblIscilikToplam.Text = $"Toplam İşçilik: {isc:N2} ₺";
            _lblTahminiNetKar.Text = AktifIslemTuru == IslemTuru.Satis
                ? $"Canlı Net İşlem Kârı: {(netKar >= 0 ? "+" : "")}{netKar:N2} ₺"
                : "Bozdurma İşlemi (Kasaya Altın Girişi)";
            _lblTahminiNetKar.Appearance.ForeColor = netKar >= 0 ? TemaPaleti.Yesil : TemaPaleti.Kirmizi;
            _lblGenelToplam.Text = $"GENEL TOPLAM: {genel:N2} ₺";
            KarKorumaKontrolEt();
        }

        private void SatisiTamamlaVeFisKes()
        {
            if (_sepet.Count == 0)
            {
                XtraMessageBox.Show("Sepet boş! Önce ürün ekleyin veya AI Akıllı Sepet kullanın.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var seciliMusteri = _lueMusteri.GetSelectedDataRow() as Musteri;
                var odeme = _cmbOdeme.SelectedIndex switch
                {
                    1 => OdemeYontemi.KrediKarti,
                    2 => OdemeYontemi.HavaleEft,
                    3 => OdemeYontemi.Karisik,
                    _ => OdemeYontemi.Nakit
                };

                var satis = new Satis
                {
                    MusteriId = seciliMusteri?.Id ?? 1,
                    MusteriAdi = seciliMusteri?.AdSoyad ?? "Perakende Müşteri",
                    MusteriTelefon = seciliMusteri?.Telefon ?? "",
                    IslemTuru = AktifIslemTuru,
                    OdemeYontemi = odeme,
                    IndirimTutari = _spIndirim.Value,
                    KasiyerAdi = string.IsNullOrWhiteSpace(AktifKasiyerAdi) ? "Kaan Mert KEKLİK" : AktifKasiyerAdi,
                    Aciklama = _txtAciklama.Text?.Trim() ?? "",
                    Kalemler = _sepet.ToList()
                };

                var kaydedilen = _db.SatisKaydet(satis);
                _sonKesilenSatis = kaydedilen;

                _sepet.Clear();
                _spIndirim.Value = 0m;
                _txtAciklama.Text = string.Empty;
                ToplamlariGuncelle();
                VerileriYenile();

                SatisTamamlandi?.Invoke(kaydedilen);
                _fisServisi.FisiOnizle(kaydedilen);
            }
            catch (YetersizStokException ex)
            {
                XtraMessageBox.Show(ex.Message, "Yetersiz Stok", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Satış kaydedilemedi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static LabelControl KucukEtiket(string metin)
        {
            var lbl = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 8.2f);
            lbl.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            lbl.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            lbl.Appearance.Options.UseFont = true;
            lbl.Appearance.Options.UseForeColor = true;
            lbl.Appearance.Options.UseTextOptions = true;
            return lbl;
        }
    }
}
