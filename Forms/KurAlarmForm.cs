using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Services;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AureliaAI_Kuyumculuk.Forms
{
    /// <summary>
    /// Canlı Kur Alarmı Yönetimi (C# Event & Delegate Deseni).
    /// Kullanıcı belirli altın türleri için üst/alt hedef fiyat tanımlar; canlı kur eşiğe ulaştığında event tetiklenir.
    /// </summary>
    public sealed class KurAlarmForm : XtraForm
    {
        private readonly IVeritabaniServisi _db;
        private readonly KurAlarmServisi _alarmServisi;
        private readonly Kullanici _kullanici;

        private GridControl _grid;
        private GridView _view;
        private LookUpEdit _lueAltin;
        private ComboBoxEdit _cmbYon;
        private SpinEdit _spHedef;
        private TextEdit _txtNot;
        private LabelControl _lblGuncelKur;

        public KurAlarmForm(IVeritabaniServisi db, KurAlarmServisi alarmServisi, Kullanici kullanici)
        {
            _db = db;
            _alarmServisi = alarmServisi;
            _kullanici = kullanici ?? new Kullanici { AdSoyad = "Kaan Mert KEKLİK", Rol = "Yönetici" };

            Text = "KEKLİK KUYUMCULUK — Canlı Kur Alarmları (C# Event & Delegate)";
            Size = new Size(TemaPaleti.S(860), TemaPaleti.S(540));
            MinimumSize = new Size(TemaPaleti.S(760), TemaPaleti.S(480));
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = TemaPaleti.ArkaPlan;

            ArayuzOlustur();
            VerileriYukle();
        }

        private void ArayuzOlustur()
        {
            var arka = new LuksArkaPlanPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(TemaPaleti.S(16))
            };

            var ana = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            ana.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(60)));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            ana.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(116)));

            // 1) Üst Başlık Barı
            var ustKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14), TemaPaleti.S(8), TemaPaleti.S(14), TemaPaleti.S(8)), ustVurgu: true, vurguRengi: TemaPaleti.Altin);
            ustKart.Dock = DockStyle.Fill;
            ustKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(10));

            var lblBaslik = TemaPaleti.BaslikEtiketi("CANLI ALTIN KURU HEDEF ALARMLARI (EVENT / DELEGATE)", 10.2f);
            lblBaslik.Dock = DockStyle.Left;
            ustKart.Controls.Add(lblBaslik);

            var btnSil = TemaPaleti.IkincilButonOlustur("Seçili Alarmı Sil", TemaPaleti.Kirmizi, 140, 32);
            btnSil.Dock = DockStyle.Right;
            btnSil.Click += (_, _) => SeciliAlarmiSil();
            ustKart.Controls.Add(btnSil);

            var btnSimdiKontrol = TemaPaleti.IkincilButonOlustur("Şimdi Kontrol Et", TemaPaleti.Yesil, 142, 32);
            btnSimdiKontrol.Dock = DockStyle.Right;
            btnSimdiKontrol.Click += (_, _) =>
            {
                int adet = _alarmServisi.AlarmlariKontrolEt(_db.TumAltinUrunleriniGetir(), _kullanici.AdSoyad, _kullanici.Rol);
                VerileriYukle();
                if (adet == 0)
                    XtraMessageBox.Show("Aktif alarmlar canlı kurlarla karşılaştırıldı — şu an eşiğe ulaşan alarm yok.", "Kur Alarm Motoru", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            ustKart.Controls.Add(btnSimdiKontrol);
            ana.Controls.Add(ustKart, 0, 0);

            // 2) Alarm Listesi (DevExpress GridControl)
            var gridKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(10)));
            gridKart.Dock = DockStyle.Fill;
            gridKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(10));

            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            TemaPaleti.GridStilUygula(_view, 36);

            _view.Columns.AddVisible("AltinAdi", "Altın Türü").Width = TemaPaleti.S(145);
            _view.Columns.AddVisible("KosulMetni", "Tetikleme Koşulu").Width = TemaPaleti.S(210);
            _view.Columns.AddVisible("DurumMetni", "Durum").Width = TemaPaleti.S(165);
            _view.Columns.AddVisible("Not", "Not / Strateji");
            _view.RowCellStyle += (s, e) =>
            {
                if (_view.GetRow(e.RowHandle) is KurAlarmi a && e.Column.FieldName == "DurumMetni")
                {
                    e.Appearance.ForeColor = a.Aktif ? TemaPaleti.Yesil : TemaPaleti.AltinParlak;
                    e.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
                }
            };

            gridKart.Controls.Add(_grid);
            ana.Controls.Add(gridKart, 0, 1);

            // 3) Yeni Alarm Kurma Paneli
            var yeniKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14), TemaPaleti.S(10), TemaPaleti.S(14), TemaPaleti.S(10)));
            yeniKart.Dock = DockStyle.Fill;

            var f = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(22)));
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(36)));
            f.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            f.Controls.Add(Etiket("Altın Türü"), 0, 0);
            f.Controls.Add(Etiket("Alarm Koşulu"), 1, 0);
            f.Controls.Add(Etiket("Hedef Satış (₺)"), 2, 0);
            f.Controls.Add(Etiket("Açıklama / Not"), 3, 0);
            f.Controls.Add(Etiket("İşlem"), 4, 0);

            _lueAltin = new LookUpEdit { Dock = DockStyle.Fill };
            _lueAltin.Properties.DisplayMember = "Ad";
            _lueAltin.Properties.ValueMember = "Kod";
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Altın Türü"));
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("SatisFiyati", "Canlı Satış"));
            _lueAltin.EditValueChanged += (_, _) => AltinSecimiDegisti();

            _cmbYon = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbYon.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbYon.Properties.Items.AddRange(new object[] { "Üzerine Çıkınca (≥)", "Altına Düşünce (≤)" });
            _cmbYon.SelectedIndex = 0;

            _spHedef = new SpinEdit { Dock = DockStyle.Fill };
            _spHedef.Properties.MinValue = 1;
            _spHedef.Properties.MaxValue = 1_000_000;
            _spHedef.Properties.Increment = 10;

            _txtNot = new TextEdit { Dock = DockStyle.Fill };
            _txtNot.Properties.NullValuePrompt = "Örn: Alım fırsatı...";

            var btnEkle = TemaPaleti.AltinButonOlustur("Alarm Kur", 120, 34);
            btnEkle.Dock = DockStyle.Fill;
            btnEkle.Click += (_, _) => YeniAlarmKaydet();

            f.Controls.Add(_lueAltin, 0, 1);
            f.Controls.Add(_cmbYon, 1, 1);
            f.Controls.Add(_spHedef, 2, 1);
            f.Controls.Add(_txtNot, 3, 1);
            f.Controls.Add(btnEkle, 4, 1);

            _lblGuncelKur = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _lblGuncelKur.Appearance.Font = new Font("Segoe UI Semibold", 8.4f);
            _lblGuncelKur.Appearance.ForeColor = TemaPaleti.Altin;
            _lblGuncelKur.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _lblGuncelKur.Appearance.Options.UseFont = true;
            _lblGuncelKur.Appearance.Options.UseForeColor = true;
            _lblGuncelKur.Appearance.Options.UseTextOptions = true;
            f.Controls.Add(_lblGuncelKur, 0, 2);
            f.SetColumnSpan(_lblGuncelKur, 5);

            yeniKart.Controls.Add(f);
            ana.Controls.Add(yeniKart, 0, 2);

            arka.Controls.Add(ana);
            Controls.Add(arka);
            TemaPaleti.TumEditorlereLuksStilUygula(this);
        }

        private void VerileriYukle()
        {
            var urunler = _db.TumAltinUrunleriniGetir();
            object secili = _lueAltin.EditValue;
            _lueAltin.Properties.DataSource = urunler;
            _lueAltin.EditValue = secili ?? urunler.FirstOrDefault(u => u.Kod == "GRAM")?.Kod ?? urunler.FirstOrDefault()?.Kod;
            _grid.DataSource = _db.KurAlarmlariniGetir();
            _view.RefreshData();
            AltinSecimiDegisti();
        }

        private void AltinSecimiDegisti()
        {
            if (_lueAltin.GetSelectedDataRow() is AltinUrunu u)
            {
                _spHedef.Value = Math.Round(u.SatisFiyati * 1.01m, 2);
                _lblGuncelKur.Text = $"Canlı Kur: {u.Ad} → Alış: {u.AlisFiyati:N2} ₺  |  Satış: {u.SatisFiyati:N2} ₺   •   Her 5 saniyede bir otomatik kontrol edilir.";
            }
        }

        private void YeniAlarmKaydet()
        {
            if (_lueAltin.GetSelectedDataRow() is not AltinUrunu u) return;
            try
            {
                var alarm = new KurAlarmi
                {
                    AltinKodu = u.Kod,
                    AltinAdi = u.Ad,
                    Yon = _cmbYon.SelectedIndex == 0 ? AlarmYonu.UstuneCikinca : AlarmYonu.AltinaDusunce,
                    HedefFiyat = _spHedef.Value,
                    Not = _txtNot.Text?.Trim() ?? ""
                };
                _db.KurAlarmiEkle(alarm);
                _db.LogEkle(_kullanici.AdSoyad, _kullanici.Rol, "KUR ALARMI", $"Yeni alarm kuruldu: {u.Ad} {alarm.KosulMetni}");
                _txtNot.Text = string.Empty;

                // Yeni kurulan alarm anında koşulu sağlıyorsa hemen kontrol et!
                _alarmServisi.AlarmlariKontrolEt(_db.TumAltinUrunleriniGetir(), _kullanici.AdSoyad, _kullanici.Rol);
                VerileriYukle();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SeciliAlarmiSil()
        {
            if (_view.GetFocusedRow() is not KurAlarmi a) return;
            _db.KurAlarmiSil(a.Id);
            _db.LogEkle(_kullanici.AdSoyad, _kullanici.Rol, "KUR ALARMI", $"Alarm silindi: {a.AltinAdi} ({a.KosulMetni})");
            VerileriYukle();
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
