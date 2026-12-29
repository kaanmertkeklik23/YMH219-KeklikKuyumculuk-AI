using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Services;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;

namespace AureliaAI_Kuyumculuk.Controls
{
    /// <summary>
    /// DPI-Uyarlı Satış & Bozdurma Fiş Arşivi + Müşteri Yönetimi + Emanet Altın & Veresiye (Has Cari) Modülü.
    /// </summary>
    public sealed class GecmisMusteriControl : XtraUserControl
    {
        private readonly IVeritabaniServisi _db;
        private readonly FisYazdirmaServisi _fisServisi;
        private readonly Kullanici _aktifKullanici;

        public event Action MusteriEklendi;

        private GridControl _gridSatislar, _gridKalemler, _gridMusteriler, _gridEmanet, _gridLoglar;
        private GridView _viewSatislar, _viewKalemler, _viewMusteriler, _viewEmanet, _viewLoglar;

        private TextEdit _txtAdSoyad, _txtTelefon, _txtTc, _txtEposta, _txtNot;

        // Emanet Altın & Veresiye formu
        private LookUpEdit _lueEmMusteri, _lueEmAltin;
        private ComboBoxEdit _cmbEmTur;
        private SpinEdit _spEmMiktar;
        private TextEdit _txtEmNot;

        public GecmisMusteriControl(IVeritabaniServisi db, FisYazdirmaServisi fisServisi, Kullanici aktifKullanici = null)
        {
            _db = db;
            _fisServisi = fisServisi;
            _aktifKullanici = aktifKullanici ?? new Kullanici { AdSoyad = "Kaan Mert KEKLİK", Rol = "Yönetici" };
            Dock = DockStyle.Fill;
            BackColor = TemaPaleti.ArkaPlan;

            ArayuzOlustur();
            VerileriYenile();
        }

        private void ArayuzOlustur()
        {
            var arkaPlan = new LuksArkaPlanPanel { Dock = DockStyle.Fill, Padding = new Padding(TemaPaleti.S(14), TemaPaleti.S(10), TemaPaleti.S(14), TemaPaleti.S(14)) };
            var tab = new XtraTabControl { Dock = DockStyle.Fill };

            // ══ TAB 1: Satış ve Bozdurma Geçmişi ══
            var pageSatis = new XtraTabPage { Text = "Satış ve Bozdurma Geçmişi", BackColor = TemaPaleti.ArkaPlan };
            var satisLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(TemaPaleti.S(10)), BackColor = Color.Transparent };
            satisLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(52)));
            satisLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            satisLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

            var aracBar = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            aracBar.Dock = DockStyle.Fill;
            aracBar.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var baslik = TemaPaleti.BaslikEtiketi("GEÇMİŞ İŞLEMLER & QR FİŞ ARŞİVİ", 9.6f);
            baslik.Dock = DockStyle.Left;
            aracBar.Controls.Add(baslik);

            var btnExcel = TemaPaleti.IkincilButonOlustur("Excel Aktar", TemaPaleti.Yesil, 120, 32);
            btnExcel.Dock = DockStyle.Right;
            btnExcel.Click += (_, _) => SatisExcelAktar();
            aracBar.Controls.Add(btnExcel);

            var btnPdf = TemaPaleti.IkincilButonOlustur("Fişi PDF Kaydet", TemaPaleti.Mavi, 138, 32);
            btnPdf.Dock = DockStyle.Right;
            btnPdf.Click += (_, _) =>
            {
                if (_viewSatislar.GetFocusedRow() is Satis s)
                {
                    string yol = _fisServisi.PdfOlarakKaydet(s, this);
                    if (!string.IsNullOrWhiteSpace(yol))
                        XtraMessageBox.Show($"PDF kaydedildi:\n{yol}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            aracBar.Controls.Add(btnPdf);

            var btnOnizle = TemaPaleti.AltinButonOlustur("Fişi Önizle / Yazdır", 168, 32);
            btnOnizle.Dock = DockStyle.Right;
            btnOnizle.Click += (_, _) =>
            {
                if (_viewSatislar.GetFocusedRow() is Satis s) _fisServisi.FisiOnizle(s);
            };
            aracBar.Controls.Add(btnOnizle);
            satisLayout.Controls.Add(aracBar, 0, 0);

            _gridSatislar = new GridControl { Dock = DockStyle.Fill };
            _viewSatislar = new GridView(_gridSatislar);
            _gridSatislar.MainView = _viewSatislar;
            TemaPaleti.GridStilUygula(_viewSatislar, 36);
            _viewSatislar.OptionsFind.AlwaysVisible = true;
            _viewSatislar.OptionsView.ShowFooter = true;
            SatisKolonlariniHazirla();
            _viewSatislar.FocusedRowChanged += (_, _) => SeciliSatisKalemleriniYukle();
            _viewSatislar.RowCellStyle += (s, e) =>
            {
                if (_viewSatislar.GetRow(e.RowHandle) is Satis st && e.Column.FieldName == "IslemTuruMetni")
                {
                    e.Appearance.ForeColor = st.IslemTuru == IslemTuru.Satis ? TemaPaleti.Yesil : TemaPaleti.Kirmizi;
                    e.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
                }
            };
            satisLayout.Controls.Add(_gridSatislar, 0, 1);

            var detayKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(10), TemaPaleti.S(8), TemaPaleti.S(10), TemaPaleti.S(10)));
            detayKart.Dock = DockStyle.Fill;
            detayKart.Margin = new Padding(0, TemaPaleti.S(8), 0, 0);
            var lblDetay = TemaPaleti.BaslikEtiketi("SEÇİLİ FİŞİN ALTIN KALEMLERİ", 9.2f);
            lblDetay.Dock = DockStyle.Top;
            lblDetay.Height = TemaPaleti.S(26);
            detayKart.Controls.Add(lblDetay);

            _gridKalemler = new GridControl { Dock = DockStyle.Fill };
            _viewKalemler = new GridView(_gridKalemler);
            _gridKalemler.MainView = _viewKalemler;
            TemaPaleti.GridStilUygula(_viewKalemler, 34);
            KalemKolonlariniHazirla();
            detayKart.Controls.Add(_gridKalemler);
            _gridKalemler.BringToFront();
            satisLayout.Controls.Add(detayKart, 0, 2);

            pageSatis.Controls.Add(satisLayout);
            tab.TabPages.Add(pageSatis);

            // ══ TAB 2: Emanet Altın ve Veresiye (Has Cari) ══
            var pageEmanet = new XtraTabPage { Text = "Emanet Altın ve Veresiye", BackColor = TemaPaleti.ArkaPlan };
            var emLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(TemaPaleti.S(10)), BackColor = Color.Transparent };
            emLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67));
            emLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));

            var emSol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
            emSol.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(50)));
            emSol.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var emBar = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            emBar.Dock = DockStyle.Fill;
            emBar.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));
            var lblEm = TemaPaleti.BaslikEtiketi("EMANET KASA & VERESİYE (CANLI KUR DEĞERLEMELİ)", 9.4f);
            lblEm.Dock = DockStyle.Left;
            emBar.Controls.Add(lblEm);

            var btnTeslim = TemaPaleti.AltinButonOlustur("Teslim Edildi İşaretle", 172, 30);
            btnTeslim.Dock = DockStyle.Right;
            btnTeslim.Click += (_, _) =>
            {
                if (_viewEmanet.GetFocusedRow() is EmanetKaydi ek && !ek.TeslimEdildi)
                {
                    _db.EmanetTeslimEt(ek.Id);
                    _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "EMANET", $"Emanet/cari teslim edildi: {ek.MusteriAdi} ({ek.Miktar:N2} {ek.Birim} {ek.AltinAdi})");
                    VerileriYenile();
                    XtraMessageBox.Show($"'{ek.MusteriAdi}' emanet/cari kaydı kapatıldı.", "Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            emBar.Controls.Add(btnTeslim);
            emSol.Controls.Add(emBar, 0, 0);

            _gridEmanet = new GridControl { Dock = DockStyle.Fill };
            _viewEmanet = new GridView(_gridEmanet);
            _gridEmanet.MainView = _viewEmanet;
            TemaPaleti.GridStilUygula(_viewEmanet, 36);
            _viewEmanet.OptionsView.ShowFooter = true;
            EmanetKolonlariniHazirla();
            _viewEmanet.RowCellStyle += (s, e) =>
            {
                if (_viewEmanet.GetRow(e.RowHandle) is EmanetKaydi ek)
                {
                    if (e.Column.FieldName == "DurumMetni")
                    {
                        e.Appearance.ForeColor = ek.TeslimEdildi ? TemaPaleti.Yesil : TemaPaleti.AltinParlak;
                        e.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
                    }
                    else if (e.Column.FieldName == "TurMetni")
                    {
                        e.Appearance.ForeColor = ek.Tur == EmanetTuru.MusteriEmaneti ? TemaPaleti.Mavi : TemaPaleti.Kirmizi;
                    }
                }
            };
            emSol.Controls.Add(_gridEmanet, 0, 1);
            emLayout.Controls.Add(emSol, 0, 0);

            // Sağ: Yeni Emanet / Veresiye Kaydı
            var emSagKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(16)));
            emSagKart.Dock = DockStyle.Fill;
            emSagKart.Margin = new Padding(TemaPaleti.S(12), 0, 0, 0);

            var ef = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 13, BackColor = Color.Transparent };
            ef.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(30)));
            for (int i = 0; i < 5; i++)
            {
                ef.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(22)));
                ef.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(36)));
            }
            ef.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(48)));
            ef.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            ef.Controls.Add(TemaPaleti.BaslikEtiketi("YENİ EMANET / VERESİYE KAYDI", 9.8f), 0, 0);

            ef.Controls.Add(Etiket("Müşteri"), 0, 1);
            _lueEmMusteri = new LookUpEdit { Dock = DockStyle.Fill };
            _lueEmMusteri.Properties.DisplayMember = "AdSoyad";
            _lueEmMusteri.Properties.ValueMember = "Id";
            _lueEmMusteri.Properties.Columns.Add(new LookUpColumnInfo("AdSoyad", "Müşteri"));
            ef.Controls.Add(_lueEmMusteri, 0, 2);

            ef.Controls.Add(Etiket("Kayıt Türü"), 0, 3);
            _cmbEmTur = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbEmTur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbEmTur.Properties.Items.AddRange(new object[] { "Müşteri Emaneti (Kasada)", "Veresiye / Has Alacak" });
            _cmbEmTur.SelectedIndex = 0;
            ef.Controls.Add(_cmbEmTur, 0, 4);

            ef.Controls.Add(Etiket("Altın Türü"), 0, 5);
            _lueEmAltin = new LookUpEdit { Dock = DockStyle.Fill };
            _lueEmAltin.Properties.DisplayMember = "Ad";
            _lueEmAltin.Properties.ValueMember = "Kod";
            _lueEmAltin.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Altın Türü"));
            ef.Controls.Add(_lueEmAltin, 0, 6);

            ef.Controls.Add(Etiket("Miktar (Gram / Adet)"), 0, 7);
            _spEmMiktar = new SpinEdit { Dock = DockStyle.Fill, Value = 1m };
            _spEmMiktar.Properties.MinValue = 0.01m;
            _spEmMiktar.Properties.MaxValue = 10000m;
            ef.Controls.Add(_spEmMiktar, 0, 8);

            ef.Controls.Add(Etiket("Açıklama"), 0, 9);
            _txtEmNot = new TextEdit { Dock = DockStyle.Fill };
            _txtEmNot.Properties.NullValuePrompt = "Örn: Düğün emaneti / vade notu...";
            ef.Controls.Add(_txtEmNot, 0, 10);

            var btnEmKaydet = TemaPaleti.AltinButonOlustur("Emanet / Cari Kaydet", 180, 38);
            btnEmKaydet.Dock = DockStyle.Fill;
            btnEmKaydet.Margin = new Padding(0, TemaPaleti.S(8), 0, 0);
            btnEmKaydet.Click += (_, _) => YeniEmanetKaydet();
            ef.Controls.Add(btnEmKaydet, 0, 11);

            emSagKart.Controls.Add(ef);
            emLayout.Controls.Add(emSagKart, 1, 0);
            pageEmanet.Controls.Add(emLayout);
            tab.TabPages.Add(pageEmanet);

            // ══ TAB 3: Müşteriler ══
            var pageMusteri = new XtraTabPage { Text = "Müşteriler ve Cari Kayıt", BackColor = TemaPaleti.ArkaPlan };
            var musLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(TemaPaleti.S(10)), BackColor = Color.Transparent };
            musLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            musLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

            _gridMusteriler = new GridControl { Dock = DockStyle.Fill };
            _viewMusteriler = new GridView(_gridMusteriler);
            _gridMusteriler.MainView = _viewMusteriler;
            TemaPaleti.GridStilUygula(_viewMusteriler, 36);
            _viewMusteriler.OptionsFind.AlwaysVisible = true;
            MusteriKolonlariniHazirla();
            musLayout.Controls.Add(_gridMusteriler, 0, 0);

            var yeniMusKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(16)));
            yeniMusKart.Dock = DockStyle.Fill;
            yeniMusKart.Margin = new Padding(TemaPaleti.S(12), 0, 0, 0);

            var f = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 13, BackColor = Color.Transparent };
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(30)));
            for (int i = 0; i < 5; i++)
            {
                f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(22)));
                f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(36)));
            }
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(48)));
            f.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            f.Controls.Add(TemaPaleti.BaslikEtiketi("YENİ MÜŞTERİ KAYDI", 10.0f), 0, 0);
            f.Controls.Add(Etiket("Ad Soyad *"), 0, 1); _txtAdSoyad = new TextEdit { Dock = DockStyle.Fill }; f.Controls.Add(_txtAdSoyad, 0, 2);
            f.Controls.Add(Etiket("Telefon"), 0, 3); _txtTelefon = new TextEdit { Dock = DockStyle.Fill }; f.Controls.Add(_txtTelefon, 0, 4);
            f.Controls.Add(Etiket("TC / Vergi No"), 0, 5); _txtTc = new TextEdit { Dock = DockStyle.Fill }; f.Controls.Add(_txtTc, 0, 6);
            f.Controls.Add(Etiket("E-Posta"), 0, 7); _txtEposta = new TextEdit { Dock = DockStyle.Fill }; f.Controls.Add(_txtEposta, 0, 8);
            f.Controls.Add(Etiket("Müşteri Notu"), 0, 9); _txtNot = new TextEdit { Dock = DockStyle.Fill }; f.Controls.Add(_txtNot, 0, 10);

            var btnMusEkle = TemaPaleti.AltinButonOlustur("Müşteriyi Kaydet", 180, 38);
            btnMusEkle.Dock = DockStyle.Fill;
            btnMusEkle.Margin = new Padding(0, TemaPaleti.S(8), 0, 0);
            btnMusEkle.Click += (_, _) => YeniMusteriKaydet();
            f.Controls.Add(btnMusEkle, 0, 11);

            yeniMusKart.Controls.Add(f);
            musLayout.Controls.Add(yeniMusKart, 1, 0);
            pageMusteri.Controls.Add(musLayout);
            tab.TabPages.Add(pageMusteri);

            // ══ TAB 4: Denetim Logları ve Güvenlik (Audit Trail) ══
            var pageLog = new XtraTabPage { Text = "Denetim Logları ve Güvenlik", BackColor = TemaPaleti.ArkaPlan };
            var logLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(TemaPaleti.S(10)), BackColor = Color.Transparent };
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(52)));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var logBar = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            logBar.Dock = DockStyle.Fill;
            logBar.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));
            var lblLogBaslik = TemaPaleti.BaslikEtiketi($"DENETİM İZİ (AUDIT LOG)  •  AKTİF ROL: {_aktifKullanici.Rol.ToUpperInvariant()}", 9.5f);
            lblLogBaslik.Dock = DockStyle.Left;
            logBar.Controls.Add(lblLogBaslik);

            var btnLogExcel = TemaPaleti.IkincilButonOlustur("Logları Excel'e Aktar", TemaPaleti.Yesil, 152, 32);
            btnLogExcel.Dock = DockStyle.Right;
            btnLogExcel.Click += (_, _) =>
            {
                using var sfd = new SaveFileDialog { Filter = "Excel Dosyası (*.xlsx)|*.xlsx", FileName = $"KeklikKuyumculuk_Denetim_Loglari_{DateTime.Now:yyyyMMdd_HHmm}.xlsx" };
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    _gridLoglar.ExportToXlsx(sfd.FileName);
                    XtraMessageBox.Show($"Denetim logları aktarıldı:\n{sfd.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            logBar.Controls.Add(btnLogExcel);

            var btnLogYenile = TemaPaleti.AltinButonOlustur("Logları Yenile", 126, 32);
            btnLogYenile.Dock = DockStyle.Right;
            btnLogYenile.Click += (_, _) => _gridLoglar.DataSource = _db.LoglariGetir(300);
            logBar.Controls.Add(btnLogYenile);
            logLayout.Controls.Add(logBar, 0, 0);

            _gridLoglar = new GridControl { Dock = DockStyle.Fill };
            _viewLoglar = new GridView(_gridLoglar);
            _gridLoglar.MainView = _viewLoglar;
            TemaPaleti.GridStilUygula(_viewLoglar, 34);
            _viewLoglar.OptionsFind.AlwaysVisible = true;
            _viewLoglar.OptionsFind.FindNullPrompt = "Kullanıcı, işlem türü veya detay ara...";
            LogKolonlariniHazirla();
            _viewLoglar.RowCellStyle += (s, e) =>
            {
                if (_viewLoglar.GetRow(e.RowHandle) is IslemLogu lg && e.Column.FieldName == "IslemTuru")
                {
                    e.Appearance.Font = new Font("Segoe UI Semibold", 8.6f);
                    e.Appearance.ForeColor = lg.IslemTuru switch
                    {
                        "SATIŞ" => TemaPaleti.Yesil,
                        "BOZDURMA" => TemaPaleti.Kirmizi,
                        "KUR ALARMI" => TemaPaleti.AltinParlak,
                        "YEDEKLEME" => TemaPaleti.Mavi,
                        _ => TemaPaleti.Altin
                    };
                }
            };
            logLayout.Controls.Add(_gridLoglar, 0, 1);
            pageLog.Controls.Add(logLayout);
            tab.TabPages.Add(pageLog);

            arkaPlan.Controls.Add(tab);
            Controls.Add(arkaPlan);
        }

        private void SatisKolonlariniHazirla()
        {
            _viewSatislar.Columns.Clear();
            var cFis = _viewSatislar.Columns.AddVisible("FisNo", "Fiş No"); cFis.Width = TemaPaleti.S(148);
            var cTar = _viewSatislar.Columns.AddVisible("Tarih", "Tarih / Saat"); cTar.DisplayFormat.FormatType = FormatType.DateTime; cTar.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            var cTur = _viewSatislar.Columns.AddVisible("IslemTuruMetni", "İşlem Türü"); cTur.Width = TemaPaleti.S(120);
            var cMus = _viewSatislar.Columns.AddVisible("MusteriAdi", "Müşteri"); cMus.Width = TemaPaleti.S(150);
            var cOde = _viewSatislar.Columns.AddVisible("OdemeYontemiMetni", "Ödeme"); cOde.Width = TemaPaleti.S(105);
            var cIsc = _viewSatislar.Columns.AddVisible("ToplamIscilik", "İşçilik"); cIsc.DisplayFormat.FormatType = FormatType.Numeric; cIsc.DisplayFormat.FormatString = "#,##0.00 ₺";
            var cTop = _viewSatislar.Columns.AddVisible("GenelToplam", "Genel Toplam"); cTop.DisplayFormat.FormatType = FormatType.Numeric; cTop.DisplayFormat.FormatString = "#,##0.00 ₺"; cTop.MinWidth = TemaPaleti.S(150); cTop.Width = TemaPaleti.S(160);
            cTop.Summary.Add(SummaryItemType.Sum, "GenelToplam", "{0:N2} ₺");
            cFis.Summary.Add(SummaryItemType.Count, "FisNo", "{0} İşlem");
        }

        private void KalemKolonlariniHazirla()
        {
            _viewKalemler.Columns.Clear();
            _viewKalemler.Columns.AddVisible("AltinAdi", "Altın Türü");
            _viewKalemler.Columns.AddVisible("Ayar", "Ayar");
            var cMik = _viewKalemler.Columns.AddVisible("Miktar", "Miktar"); cMik.DisplayFormat.FormatType = FormatType.Numeric; cMik.DisplayFormat.FormatString = "#,##0.00";
            _viewKalemler.Columns.AddVisible("Birim", "Birim");
            var cBf = _viewKalemler.Columns.AddVisible("BirimFiyat", "Birim Fiyat"); cBf.DisplayFormat.FormatType = FormatType.Numeric; cBf.DisplayFormat.FormatString = "#,##0.00 ₺";
            var cIs = _viewKalemler.Columns.AddVisible("IscilikTutari", "İşçilik"); cIs.DisplayFormat.FormatType = FormatType.Numeric; cIs.DisplayFormat.FormatString = "#,##0.00 ₺";
            var cTu = _viewKalemler.Columns.AddVisible("GenelTutar", "Tutar"); cTu.DisplayFormat.FormatType = FormatType.Numeric; cTu.DisplayFormat.FormatString = "#,##0.00 ₺";
        }

        private void EmanetKolonlariniHazirla()
        {
            _viewEmanet.Columns.Clear();
            _viewEmanet.Columns.AddVisible("MusteriAdi", "Müşteri");
            _viewEmanet.Columns.AddVisible("TurMetni", "Kayıt Türü");
            _viewEmanet.Columns.AddVisible("AltinAdi", "Altın Türü");
            var cMik = _viewEmanet.Columns.AddVisible("Miktar", "Miktar"); cMik.DisplayFormat.FormatType = FormatType.Numeric; cMik.DisplayFormat.FormatString = "#,##0.00";
            _viewEmanet.Columns.AddVisible("Birim", "Birim");
            var cTl = _viewEmanet.Columns.AddVisible("CanliTlDegeri", "Canlı TL Değeri"); cTl.DisplayFormat.FormatType = FormatType.Numeric; cTl.DisplayFormat.FormatString = "#,##0.00 ₺"; cTl.MinWidth = TemaPaleti.S(140);
            cTl.Summary.Add(SummaryItemType.Sum, "CanliTlDegeri", "{0:N0} ₺");
            _viewEmanet.Columns.AddVisible("DurumMetni", "Durum");
            _viewEmanet.Columns.AddVisible("Aciklama", "Not");
        }

        private void MusteriKolonlariniHazirla()
        {
            _viewMusteriler.Columns.Clear();
            _viewMusteriler.Columns.AddVisible("AdSoyad", "Ad Soyad");
            _viewMusteriler.Columns.AddVisible("Telefon", "Telefon");
            _viewMusteriler.Columns.AddVisible("TcVergiNo", "TC / Vergi No");
            _viewMusteriler.Columns.AddVisible("Notlar", "Notlar");
            var cHacim = _viewMusteriler.Columns.AddVisible("ToplamIslemHacmi", "Toplam İşlem Hacmi");
            cHacim.DisplayFormat.FormatType = FormatType.Numeric;
            cHacim.DisplayFormat.FormatString = "#,##0.00 ₺";
        }

        private void LogKolonlariniHazirla()
        {
            _viewLoglar.Columns.Clear();
            var cTar = _viewLoglar.Columns.AddVisible("Tarih", "Tarih / Saat");
            cTar.DisplayFormat.FormatType = FormatType.DateTime;
            cTar.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm:ss";
            cTar.Width = TemaPaleti.S(142);
            _viewLoglar.Columns.AddVisible("KullaniciAdi", "Kullanıcı").Width = TemaPaleti.S(140);
            _viewLoglar.Columns.AddVisible("Rol", "Rol").Width = TemaPaleti.S(108);
            _viewLoglar.Columns.AddVisible("IslemTuru", "İşlem Türü").Width = TemaPaleti.S(115);
            _viewLoglar.Columns.AddVisible("Detay", "İşlem Detayı");
        }

        public void VerileriYenile()
        {
            var musteriler = _db.MusterileriGetir();
            var altinlar = _db.TumAltinUrunleriniGetir();

            _gridSatislar.DataSource = _db.SatislariGetir(200);
            _gridMusteriler.DataSource = musteriler;
            _gridEmanet.DataSource = _db.EmanetleriGetir();
            _gridLoglar.DataSource = _db.LoglariGetir(300);

            object secMus = _lueEmMusteri.EditValue;
            _lueEmMusteri.Properties.DataSource = musteriler;
            _lueEmMusteri.EditValue = secMus ?? musteriler.FirstOrDefault()?.Id;

            object secAlt = _lueEmAltin.EditValue;
            _lueEmAltin.Properties.DataSource = altinlar;
            _lueEmAltin.EditValue = secAlt ?? altinlar.FirstOrDefault()?.Kod;

            SeciliSatisKalemleriniYukle();
        }

        private void SeciliSatisKalemleriniYukle()
        {
            if (_viewSatislar.GetFocusedRow() is Satis s)
                _gridKalemler.DataSource = _db.SatisDetayGetir(s.Id)?.Kalemler;
            else
                _gridKalemler.DataSource = null;
        }

        private void YeniEmanetKaydet()
        {
            try
            {
                var mus = _lueEmMusteri.GetSelectedDataRow() as Musteri;
                var alt = _lueEmAltin.GetSelectedDataRow() as AltinUrunu;
                if (mus == null || alt == null) return;

                _db.EmanetEkle(new EmanetKaydi
                {
                    MusteriId = mus.Id,
                    MusteriAdi = mus.AdSoyad,
                    AltinKodu = alt.Kod,
                    AltinAdi = alt.Ad,
                    Miktar = _spEmMiktar.Value,
                    Birim = alt.Birim,
                    Tur = _cmbEmTur.SelectedIndex == 0 ? EmanetTuru.MusteriEmaneti : EmanetTuru.VeresiyeAlacak,
                    Aciklama = _txtEmNot.Text?.Trim() ?? ""
                });
                _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "EMANET",
                    $"Yeni emanet/cari: {mus.AdSoyad} • {_spEmMiktar.Value:N2} {alt.Birim} {alt.Ad}");

                _txtEmNot.Text = string.Empty;
                _spEmMiktar.Value = 1m;
                VerileriYenile();
                XtraMessageBox.Show("Emanet / cari altın kaydı oluşturuldu.", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void YeniMusteriKaydet()
        {
            try
            {
                _db.MusteriEkle(new Musteri
                {
                    AdSoyad = _txtAdSoyad.Text,
                    Telefon = _txtTelefon.Text,
                    TcVergiNo = _txtTc.Text,
                    Eposta = _txtEposta.Text,
                    Notlar = _txtNot.Text
                });
                _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "MÜŞTERİ", $"Yeni müşteri kaydı: {_txtAdSoyad.Text}");

                _txtAdSoyad.Text = _txtTelefon.Text = _txtTc.Text = _txtEposta.Text = _txtNot.Text = string.Empty;
                VerileriYenile();
                MusteriEklendi?.Invoke();
                XtraMessageBox.Show("Müşteri başarıyla kaydedildi.", "Kayıt Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SatisExcelAktar()
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
                FileName = $"KeklikKuyumculuk_Satis_Gecmisi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            _gridSatislar.ExportToXlsx(sfd.FileName);
            XtraMessageBox.Show($"Satış geçmişi Excel'e aktarıldı:\n{sfd.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static LabelControl Etiket(string metin)
        {
            var l = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            l.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            l.Appearance.Font = new Font("Segoe UI Semibold", 8.2f);
            l.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            l.Appearance.Options.UseForeColor = true;
            l.Appearance.Options.UseFont = true;
            l.Appearance.Options.UseTextOptions = true;
            return l;
        }
    }
}
