using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AureliaAI_Kuyumculuk.Controls
{
    /// <summary>
    /// DPI-Uyarlı Fotoğraflı Stok, Has Kasa & Altın Kurları Yönetimi.
    /// </summary>
    public sealed class StokKurControl : XtraUserControl
    {
        private readonly IVeritabaniServisi _db;
        private readonly Kullanici _aktifKullanici;
        private readonly bool _yoneticiYetkili;
        public event Action CanliKurGuncelleIstendi;
        public event Action StokVeyaKurDegisti;
        public event Action KurAlarmlariIstendi;

        private GridControl _grid;
        private GridView _view;

        private PictureBox _pbSecili;
        private TextEdit _txtKod, _txtAd;
        private SpinEdit _spAlis, _spSatis, _spStok, _spKritik, _spIscilik;
        private AltinUrunu _seciliUrun;

        public StokKurControl(IVeritabaniServisi db, Kullanici aktifKullanici = null)
        {
            _db = db;
            _aktifKullanici = aktifKullanici ?? new Kullanici { AdSoyad = "Kaan Mert KEKLİK", Rol = "Yönetici" };
            _yoneticiYetkili = !string.Equals(_aktifKullanici.Rol, "Kasiyer", StringComparison.OrdinalIgnoreCase);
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
            ana.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(54)));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            ana.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(106)));

            // 1) Üst Araç Çubuğu
            var ustKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            ustKart.Dock = DockStyle.Fill;
            ustKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var lblBaslik = TemaPaleti.BaslikEtiketi("FOTOĞRAFLI STOK, HAS KASA & ALTIN KURLARI", 10.0f);
            lblBaslik.Dock = DockStyle.Left;
            ustKart.Controls.Add(lblBaslik);

            var btnPdf = TemaPaleti.IkincilButonOlustur("PDF Rapor", TemaPaleti.Kirmizi, 108, 32);
            btnPdf.Dock = DockStyle.Right;
            btnPdf.Click += (_, _) => DisaAktar("pdf");
            ustKart.Controls.Add(btnPdf);

            var btnExcel = TemaPaleti.IkincilButonOlustur("Excel Aktar", TemaPaleti.Yesil, 112, 32);
            btnExcel.Dock = DockStyle.Right;
            btnExcel.Click += (_, _) => DisaAktar("xlsx");
            ustKart.Controls.Add(btnExcel);

            var btnYedek = TemaPaleti.IkincilButonOlustur(_yoneticiYetkili ? "DB Yedekle" : "Yedek (Yönetici)", TemaPaleti.Mavi, 126, 32);
            btnYedek.Dock = DockStyle.Right;
            btnYedek.Enabled = _yoneticiYetkili;
            btnYedek.Click += (_, _) => VeritabaniYedekle();
            ustKart.Controls.Add(btnYedek);

            var btnAlarm = TemaPaleti.IkincilButonOlustur("Kur Alarmları", TemaPaleti.Altin, 124, 32);
            btnAlarm.Dock = DockStyle.Right;
            btnAlarm.Click += (_, _) => KurAlarmlariIstendi?.Invoke();
            ustKart.Controls.Add(btnAlarm);

            var btnCanli = TemaPaleti.AltinButonOlustur("Canlı Kuru Güncelle", 156, 32);
            btnCanli.Dock = DockStyle.Right;
            btnCanli.Click += (_, _) => CanliKurGuncelleIstendi?.Invoke();
            ustKart.Controls.Add(btnCanli);
            ana.Controls.Add(ustKart, 0, 0);

            // 2) Fotoğraflı DevExpress GridControl
            var gridKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(10)));
            gridKart.Dock = DockStyle.Fill;
            gridKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            TemaPaleti.GridStilUygula(_view, satirYuksekligi: 54);
            _view.OptionsFind.AlwaysVisible = true;
            _view.OptionsFind.FindNullPrompt = "Altın türü, kod veya ayar ara...";
            _view.OptionsView.ShowFooter = true;
            _view.OptionsView.ShowGroupPanel = true;
            _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin (DevExpress Grid)";

            KolonlariHazirla();
            _view.RowCellStyle += View_RowCellStyle;
            _view.FocusedRowChanged += (_, _) => SeciliSatiriFormaYukle();

            gridKart.Controls.Add(_grid);
            ana.Controls.Add(gridKart, 0, 1);

            // 3) Fotoğraflı Hızlı Düzenleme Paneli
            var duzenKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12), TemaPaleti.S(8), TemaPaleti.S(12), TemaPaleti.S(8)));
            duzenKart.Dock = DockStyle.Fill;

            var form = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 9, RowCount = 2, BackColor = Color.Transparent };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(70)));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 9));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(22)));
            form.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _pbSecili = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
            form.Controls.Add(_pbSecili, 0, 0);
            form.SetRowSpan(_pbSecili, 2);

            form.Controls.Add(Etiket("Kod"), 1, 0);
            form.Controls.Add(Etiket("Altın Adı"), 2, 0);
            form.Controls.Add(Etiket("Alış (₺)"), 3, 0);
            form.Controls.Add(Etiket("Satış (₺)"), 4, 0);
            form.Controls.Add(Etiket("Mevcut Stok"), 5, 0);
            form.Controls.Add(Etiket("Kritik Eşik"), 6, 0);
            form.Controls.Add(Etiket("İşçilik %"), 7, 0);
            form.Controls.Add(Etiket("İşlem"), 8, 0);

            _txtKod = new TextEdit { Dock = DockStyle.Fill, ReadOnly = true };
            _txtAd = new TextEdit { Dock = DockStyle.Fill };
            _spAlis = SayiKutusu(0, 1000000);
            _spSatis = SayiKutusu(0, 1000000);
            _spStok = SayiKutusu(0, 100000);
            _spKritik = SayiKutusu(0, 10000);
            _spIscilik = SayiKutusu(0, 60);

            var btnKaydet = TemaPaleti.AltinButonOlustur(_yoneticiYetkili ? "Güncelle" : "Yetki: Yönetici", 120, 32);
            btnKaydet.Dock = DockStyle.Fill;
            btnKaydet.Enabled = _yoneticiYetkili;
            btnKaydet.Click += (_, _) => SeciliUrunuKaydet();
            if (!_yoneticiYetkili)
            {
                _txtAd.ReadOnly = true;
                _spAlis.ReadOnly = _spSatis.ReadOnly = _spStok.ReadOnly = _spKritik.ReadOnly = _spIscilik.ReadOnly = true;
            }

            form.Controls.Add(_txtKod, 1, 1);
            form.Controls.Add(_txtAd, 2, 1);
            form.Controls.Add(_spAlis, 3, 1);
            form.Controls.Add(_spSatis, 4, 1);
            form.Controls.Add(_spStok, 5, 1);
            form.Controls.Add(_spKritik, 6, 1);
            form.Controls.Add(_spIscilik, 7, 1);
            form.Controls.Add(btnKaydet, 8, 1);

            duzenKart.Controls.Add(form);
            ana.Controls.Add(duzenKart, 0, 2);

            arkaPlan.Controls.Add(ana);
            Controls.Add(arkaPlan);
        }

        private void KolonlariHazirla()
        {
            _view.Columns.Clear();

            var picEdit = new RepositoryItemPictureEdit { SizeMode = PictureSizeMode.Zoom, NullText = "" };
            _grid.RepositoryItems.Add(picEdit);
            var cFoto = _view.Columns.AddVisible("Gorsel", "Fotoğraf");
            cFoto.ColumnEdit = picEdit;
            cFoto.Width = TemaPaleti.S(66);
            cFoto.OptionsColumn.FixedWidth = true;

            var cAd = _view.Columns.AddVisible("Ad", "Altın Türü"); cAd.Width = TemaPaleti.S(155);
            var cAyar = _view.Columns.AddVisible("Ayar", "Ayar"); cAyar.Width = TemaPaleti.S(50);
            var cAlis = _view.Columns.AddVisible("AlisFiyati", "Alış (₺)"); cAlis.DisplayFormat.FormatType = FormatType.Numeric; cAlis.DisplayFormat.FormatString = "#,##0.00 ₺";
            var cSatis = _view.Columns.AddVisible("SatisFiyati", "Satış (₺)"); cSatis.DisplayFormat.FormatType = FormatType.Numeric; cSatis.DisplayFormat.FormatString = "#,##0.00 ₺";
            var cMakas = _view.Columns.AddVisible("Makas", "Makas"); cMakas.DisplayFormat.FormatType = FormatType.Numeric; cMakas.DisplayFormat.FormatString = "#,##0.00 ₺";
            var cDeg = _view.Columns.AddVisible("DegisimYuzdesi", "Değişim"); cDeg.DisplayFormat.FormatType = FormatType.Numeric; cDeg.DisplayFormat.FormatString = "+0.00'%';-0.00'%';0.00'%'";
            var cStok = _view.Columns.AddVisible("StokMiktari", "Stok"); cStok.DisplayFormat.FormatType = FormatType.Numeric; cStok.DisplayFormat.FormatString = "#,##0.00";
            var cBirim = _view.Columns.AddVisible("Birim", "Birim"); cBirim.Width = TemaPaleti.S(54);
            var cHas = _view.Columns.AddVisible("StokHasGram", "Has (gr)"); cHas.DisplayFormat.FormatType = FormatType.Numeric; cHas.DisplayFormat.FormatString = "#,##0.00 gr";
            cHas.Summary.Add(SummaryItemType.Sum, "StokHasGram", "{0:N2} gr Has");
            var cDeger = _view.Columns.AddVisible("StokDegeri", "Stok Değeri"); cDeger.DisplayFormat.FormatType = FormatType.Numeric; cDeger.DisplayFormat.FormatString = "#,##0 ₺"; cDeger.MinWidth = TemaPaleti.S(145); cDeger.Width = TemaPaleti.S(155);
            cDeger.Summary.Add(SummaryItemType.Sum, "StokDegeri", "{0:N0} ₺");
            var cDurum = _view.Columns.AddVisible("StokDurumuMetni", "Durum"); cDurum.Width = TemaPaleti.S(96);

            cAd.Summary.Add(SummaryItemType.Count, "Ad", "{0} Altın Türü");
        }

        private void View_RowCellStyle(object sender, RowCellStyleEventArgs e)
        {
            if (_view.GetRow(e.RowHandle) is not AltinUrunu u) return;

            if (e.Column.FieldName == "DegisimYuzdesi")
            {
                e.Appearance.ForeColor = u.DegisimYuzdesi >= 0 ? TemaPaleti.Yesil : TemaPaleti.Kirmizi;
                e.Appearance.Font = new Font("Segoe UI Semibold", 9.0f);
            }
            else if (e.Column.FieldName == "SatisFiyati")
            {
                e.Appearance.ForeColor = TemaPaleti.Altin;
                e.Appearance.Font = new Font("Segoe UI Semibold", 9.2f);
            }
            else if (e.Column.FieldName == "StokDurumuMetni" || e.Column.FieldName == "StokMiktari")
            {
                if (u.StokKritikMi)
                {
                    e.Appearance.ForeColor = Color.White;
                    e.Appearance.BackColor = Color.FromArgb(145, 36, 36);
                    e.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
                }
                else if (e.Column.FieldName == "StokDurumuMetni")
                {
                    e.Appearance.ForeColor = TemaPaleti.Yesil;
                }
            }
        }

        public void VerileriYenile()
        {
            List<AltinUrunu> liste = _db.TumAltinUrunleriniGetir();
            _grid.DataSource = liste;
            _view.RefreshData();
            SeciliSatiriFormaYukle();
        }

        private void SeciliSatiriFormaYukle()
        {
            _seciliUrun = _view.GetFocusedRow() as AltinUrunu;
            if (_seciliUrun == null) return;
            _pbSecili.Image = AltinGorselDeposu.AltinGorseliGetir(_seciliUrun.Kod, TemaPaleti.S(64));
            _txtKod.Text = _seciliUrun.Kod;
            _txtAd.Text = _seciliUrun.Ad;
            _spAlis.Value = _seciliUrun.AlisFiyati;
            _spSatis.Value = _seciliUrun.SatisFiyati;
            _spStok.Value = _seciliUrun.StokMiktari;
            _spKritik.Value = _seciliUrun.KritikStokEsigi;
            _spIscilik.Value = _seciliUrun.VarsayilanIscilikOrani;
        }

        private void SeciliUrunuKaydet()
        {
            if (_seciliUrun == null) return;
            try
            {
                _seciliUrun.Ad = _txtAd.Text?.Trim() ?? _seciliUrun.Ad;
                _seciliUrun.AlisFiyati = _spAlis.Value;
                _seciliUrun.SatisFiyati = _spSatis.Value;
                _seciliUrun.StokMiktari = _spStok.Value;
                _seciliUrun.KritikStokEsigi = _spKritik.Value;
                _seciliUrun.VarsayilanIscilikOrani = _spIscilik.Value;
                _seciliUrun.Kaynak = "Manuel Güncelleme";

                _db.AltinUrunuKaydetVeyaGuncelle(_seciliUrun);
                _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "STOK/KUR",
                    $"{_seciliUrun.Ad} güncellendi → Alış: {_seciliUrun.AlisFiyati:N2} ₺, Satış: {_seciliUrun.SatisFiyati:N2} ₺, Stok: {_seciliUrun.StokMiktari:N2}");
                VerileriYenile();
                StokVeyaKurDegisti?.Invoke();
                XtraMessageBox.Show($"'{_seciliUrun.Ad}' veritabanında güncellendi.", "Güncellendi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void VeritabaniYedekle()
        {
            if (!_yoneticiYetkili)
            {
                XtraMessageBox.Show("Veritabanı yedekleme yetkisi yalnızca Yönetici veya Mağaza Sahibi rollerine aittir.", "Yetki Kısıtlı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                string varsayilanKlasor = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "KeklikKuyumculuk_Yedekler");
                System.IO.Directory.CreateDirectory(varsayilanKlasor);

                using var sfd = new SaveFileDialog
                {
                    Title = "SQLite Veritabanı Sıcak Yedeği Kaydet",
                    InitialDirectory = varsayilanKlasor,
                    Filter = "SQLite Veritabanı (*.db)|*.db",
                    FileName = $"KeklikKuyumculuk_Yedek_{DateTime.Now:yyyyMMdd_HHmmss}.db"
                };
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                _db.VeritabaniYedekle(sfd.FileName);
                long boyutKb = Math.Max(1, new System.IO.FileInfo(sfd.FileName).Length / 1024);
                _db.LogEkle(_aktifKullanici.AdSoyad, _aktifKullanici.Rol, "YEDEKLEME", $"SQLite Online Backup alındı ({boyutKb} KB): {System.IO.Path.GetFileName(sfd.FileName)}");
                XtraMessageBox.Show($"SQLite sıcak yedeği başarıyla alındı ({boyutKb} KB):\n{sfd.FileName}", "Yedekleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Yedekleme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DisaAktar(string format)
        {
            using var sfd = new SaveFileDialog
            {
                Title = format == "xlsx" ? "Stok ve Kurları Excel'e Aktar" : "Stok ve Kurları PDF Olarak Kaydet",
                Filter = format == "xlsx" ? "Excel Dosyası (*.xlsx)|*.xlsx" : "PDF Dosyası (*.pdf)|*.pdf",
                FileName = $"KeklikKuyumculuk_Stok_Kurlar_{DateTime.Now:yyyyMMdd_HHmm}.{format}"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            if (format == "xlsx") _grid.ExportToXlsx(sfd.FileName);
            else _grid.ExportToPdf(sfd.FileName);

            XtraMessageBox.Show($"Dosya başarıyla oluşturuldu:\n{sfd.FileName}", "Dışa Aktarım Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static SpinEdit SayiKutusu(decimal min, decimal max)
        {
            var sp = new SpinEdit { Dock = DockStyle.Fill };
            sp.Properties.MinValue = min;
            sp.Properties.MaxValue = max;
            return sp;
        }

        private static LabelControl Etiket(string metin)
        {
            var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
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
