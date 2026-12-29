using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraEditors;

namespace AureliaAI_Kuyumculuk.Forms
{
    /// <summary>
    /// Mağaza içi ikinci ekran / TV vitrini için müşteri odaklı canlı altın kur panosu.
    /// </summary>
    public sealed class MusteriKurEkraniForm : XtraForm
    {
        private readonly List<AltinVitrinKarti> _kartlar = new List<AltinVitrinKarti>();
        private LabelControl _lblSaatVeDoviz;

        public MusteriKurEkraniForm()
        {
            Text = "KEKLİK KUYUMCULUK — Müşteri Canlı Kur Vitrini";
            Size = new Size(TemaPaleti.S(1180), TemaPaleti.S(720));
            StartPosition = FormStartPosition.CenterScreen;

            var bg = new LuksArkaPlanPanel { Dock = DockStyle.Fill, Padding = new Padding(TemaPaleti.S(20)) };

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(102)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Üst Logo & Saat Banner
            var ust = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(16), TemaPaleti.S(8), TemaPaleti.S(16), TemaPaleti.S(8)), ustVurgu: true, vurguRengi: TemaPaleti.Altin);
            ust.Dock = DockStyle.Fill;
            ust.Margin = new Padding(0, 0, 0, TemaPaleti.S(14));

            var pbLogo = new PictureBox
            {
                Dock = DockStyle.Left,
                Width = TemaPaleti.S(120),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AltinGorselDeposu.LogoGetir(),
                BackColor = Color.Black
            };
            ust.Controls.Add(pbLogo);

            _lblSaatVeDoviz = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Padding = new Padding(TemaPaleti.S(18), 0, 0, 0),
                Text = "KEKLİK KUYUMCULUK — CANLI ALTIN FİYAT PANOSU"
            };
            _lblSaatVeDoviz.Appearance.Font = new Font("Georgia", 13.5f, FontStyle.Bold);
            _lblSaatVeDoviz.Appearance.ForeColor = TemaPaleti.Altin;
            _lblSaatVeDoviz.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            _lblSaatVeDoviz.Appearance.Options.UseFont = true;
            _lblSaatVeDoviz.Appearance.Options.UseForeColor = true;
            _lblSaatVeDoviz.Appearance.Options.UseTextOptions = true;
            ust.Controls.Add(_lblSaatVeDoviz);
            _lblSaatVeDoviz.BringToFront();
            root.Controls.Add(ust, 0, 0);

            // 2 Sütun x 5 Satır Büyük Müşteri Okuma Kartları
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, BackColor = Color.Transparent };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int r = 0; r < 5; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

            for (int i = 0; i < 10; i++)
            {
                var k = new AltinVitrinKarti { Dock = DockStyle.Fill };
                _kartlar.Add(k);
                grid.Controls.Add(k, i % 2, i / 2);
            }

            root.Controls.Add(grid, 0, 1);
            bg.Controls.Add(root);
            Controls.Add(bg);
        }

        public void KurlariGuncelle(List<AltinUrunu> urunler, decimal usd, decimal eur, decimal gumus, Dictionary<string, decimal> farklar = null)
        {
            _lblSaatVeDoviz.Text = $"KEKLİK KUYUMCULUK — ZİHNİ KEKLİK   •   @keklikkuyumculuk   •   0532 516 44 23\nUSD: {usd:N2} ₺   •   EUR: {eur:N2} ₺   •   GÜMÜŞ: {gumus:N2} ₺   •   İzzetpaşa / Elazığ   •   {DateTime.Now:dd.MM.yyyy HH:mm:ss}";

            for (int i = 0; i < _kartlar.Count && i < urunler.Count; i++)
            {
                decimal f = 0m;
                farklar?.TryGetValue(urunler[i].Kod, out f);
                _kartlar[i].Guncelle(urunler[i], false, f);
            }
        }
    }
}
