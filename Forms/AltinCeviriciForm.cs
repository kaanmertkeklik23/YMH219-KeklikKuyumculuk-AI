using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AureliaAI_Kuyumculuk.Forms
{
    /// <summary>
    /// Canlı Altın & Bütçe Çevirici (TL ↔ Has / Gram / Çeyrek / 22K / USD / EUR).
    /// </summary>
    public sealed class AltinCeviriciForm : XtraForm
    {
        private readonly IVeritabaniServisi _db;
        private readonly decimal _usd;
        private readonly decimal _eur;
        private List<AltinUrunu> _urunler;

        private SpinEdit _spButceTl;
        private LabelControl _lblButceSonuc;

        private LookUpEdit _lueAltin;
        private SpinEdit _spMiktar;
        private LabelControl _lblAltinSonuc;

        public AltinCeviriciForm(IVeritabaniServisi db, decimal usd, decimal eur)
        {
            _db = db;
            _usd = usd > 0 ? usd : 51.65m;
            _eur = eur > 0 ? eur : 55.18m;
            _urunler = _db.TumAltinUrunleriniGetir();

            Text = "KEKLİK KUYUMCULUK — Canlı Altın & Bütçe Çevirici";
            Size = new Size(TemaPaleti.S(860), TemaPaleti.S(540));
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            ArayuzOlustur();
            ButceHesapla();
            AltinHesapla();
        }

        private void ArayuzOlustur()
        {
            var bg = new LuksArkaPlanPanel { Dock = DockStyle.Fill, Padding = new Padding(TemaPaleti.S(18)) };
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            // SOL: TL BÜTÇE -> ALTIN KARŞILIKLARI
            var solKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(16)), ustVurgu: true, vurguRengi: TemaPaleti.AltinParlak);
            solKart.Dock = DockStyle.Fill;
            solKart.Margin = new Padding(0, 0, TemaPaleti.S(10), 0);

            var sol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            sol.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(32)));
            sol.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(42)));
            sol.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(36)));
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            sol.Controls.Add(TemaPaleti.BaslikEtiketi("BÜTÇEDEN ALTINA (TL → ALTIN)", 10f), 0, 0);

            _spButceTl = new SpinEdit { Dock = DockStyle.Fill, Value = 100000m };
            _spButceTl.Properties.MinValue = 1000m;
            _spButceTl.Properties.MaxValue = 50000000m;
            _spButceTl.Properties.Increment = 5000m;
            _spButceTl.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _spButceTl.Properties.DisplayFormat.FormatString = "#,##0 ₺";
            _spButceTl.EditValueChanged += (_, _) => ButceHesapla();
            sol.Controls.Add(_spButceTl, 0, 1);

            var preset = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, WrapContents = false };
            foreach (decimal v in new[] { 25000m, 50000m, 100000m, 250000m })
            {
                var b = TemaPaleti.IkincilButonOlustur($"{v / 1000:N0} Bin ₺", TemaPaleti.Altin, 82, 28);
                b.Click += (_, _) => _spButceTl.Value = v;
                preset.Controls.Add(b);
            }
            sol.Controls.Add(preset, 0, 2);

            _lblButceSonuc = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Padding = new Padding(TemaPaleti.S(6)) };
            _lblButceSonuc.Appearance.Font = new Font("Segoe UI Semibold", 9.2f);
            _lblButceSonuc.Appearance.ForeColor = TemaPaleti.MetinAna;
            _lblButceSonuc.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _lblButceSonuc.Appearance.Options.UseFont = true;
            _lblButceSonuc.Appearance.Options.UseForeColor = true;
            _lblButceSonuc.Appearance.Options.UseTextOptions = true;
            sol.Controls.Add(_lblButceSonuc, 0, 3);
            solKart.Controls.Add(sol);
            grid.Controls.Add(solKart, 0, 0);

            // SAĞ: ALTINDAN TL & HAS & DÖVİZE
            var sagKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(16)), ustVurgu: true, vurguRengi: TemaPaleti.Yesil);
            sagKart.Dock = DockStyle.Fill;

            var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            sag.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(32)));
            sag.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(40)));
            sag.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(40)));
            sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            sag.Controls.Add(TemaPaleti.BaslikEtiketi("ALTINDAN TL / HAS / DÖVİZE", 10f, TemaPaleti.Yesil), 0, 0);

            _lueAltin = new LookUpEdit { Dock = DockStyle.Fill };
            _lueAltin.Properties.DataSource = _urunler;
            _lueAltin.Properties.DisplayMember = "Ad";
            _lueAltin.Properties.ValueMember = "Kod";
            _lueAltin.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Altın Türü"));
            _lueAltin.EditValue = "BILEZIK22";
            _lueAltin.EditValueChanged += (_, _) => AltinHesapla();
            sag.Controls.Add(_lueAltin, 0, 1);

            _spMiktar = new SpinEdit { Dock = DockStyle.Fill, Value = 15m };
            _spMiktar.Properties.MinValue = 0.01m;
            _spMiktar.Properties.MaxValue = 10000m;
            _spMiktar.EditValueChanged += (_, _) => AltinHesapla();
            sag.Controls.Add(_spMiktar, 0, 2);

            _lblAltinSonuc = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Padding = new Padding(TemaPaleti.S(6)) };
            _lblAltinSonuc.Appearance.Font = new Font("Segoe UI Semibold", 9.4f);
            _lblAltinSonuc.Appearance.ForeColor = TemaPaleti.MetinAna;
            _lblAltinSonuc.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _lblAltinSonuc.Appearance.Options.UseFont = true;
            _lblAltinSonuc.Appearance.Options.UseForeColor = true;
            _lblAltinSonuc.Appearance.Options.UseTextOptions = true;
            sag.Controls.Add(_lblAltinSonuc, 0, 3);
            sagKart.Controls.Add(sag);
            grid.Controls.Add(sagKart, 1, 0);

            bg.Controls.Add(grid);
            Controls.Add(bg);
            TemaPaleti.TumEditorlereLuksStilUygula(this);
        }

        private void ButceHesapla()
        {
            decimal tl = _spButceTl.Value;
            var lines = new List<string>();
            foreach (var u in _urunler.Take(9))
            {
                if (u.SatisFiyati <= 0) continue;
                decimal adet = tl / u.SatisFiyati;
                string miktar = u.Birim == "Adet" ? $"{Math.Floor(adet):N0} Adet (kalan {tl - Math.Floor(adet) * u.SatisFiyati:N0} ₺)" : $"{adet:N2} gr";
                lines.Add($"• {u.Ad}:  {miktar}");
            }
            _lblButceSonuc.Text = string.Join("\n\n", lines);
        }

        private void AltinHesapla()
        {
            var u = _urunler.FirstOrDefault(x => x.Kod == _lueAltin.EditValue?.ToString());
            if (u == null) return;
            decimal m = _spMiktar.Value;
            decimal satis = Math.Round(m * u.SatisFiyati, 2);
            decimal alis = Math.Round(m * u.AlisFiyati, 2);
            decimal has = Math.Round(m * u.HasAltinKatsayisi, 3);
            decimal usd = Math.Round(satis / _usd, 2);
            decimal eur = Math.Round(satis / _eur, 2);

            _lblAltinSonuc.Text =
                $"Seçili Ürün:  {m:N2} {u.Birim} {u.Ad}\n\n" +
                $"• Canlı Satış Değeri:   {satis:N2} ₺\n\n" +
                $"• Canlı Bozdurma (Alış):  {alis:N2} ₺\n\n" +
                $"• Alış-Satış Makası:   {satis - alis:N2} ₺\n\n" +
                $"• Net 24K Has Karşılığı:  {has:N3} gr Has\n\n" +
                $"• Dolar Karşılığı:   $ {usd:N2}\n\n" +
                $"• Euro Karşılığı:   € {eur:N2}";
        }
    }
}
