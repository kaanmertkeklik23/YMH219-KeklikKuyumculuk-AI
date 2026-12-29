using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace AureliaAI_Kuyumculuk.Reports
{
    /// <summary>
    /// DevExpress XtraReport tabanlı KEKLİK KUYUMCULUK — Gün Sonu Z-Raporu ve Has Kasa Özeti.
    /// </summary>
    public sealed class GunSonuZRaporu : XtraReport
    {
        public GunSonuZRaporu(GunlukOzetDto ozet, List<AltinUrunu> urunler, List<Satis> satislar, AiAyarlari magaza, string yetkili)
        {
            PaperKind = DXPaperKind.A4;
            Margins = new DXMargins(40, 40, 34, 34);
            Font = new DXFont("Segoe UI", 9f);

            Color safSiyah = Color.FromArgb(14, 15, 20);
            Color sampanyaAltin = Color.FromArgb(216, 178, 78);
            Color koyuAltin = Color.FromArgb(168, 128, 36);
            Color fildisiZemin = Color.FromArgb(250, 248, 242);
            Color yumusakKenar = Color.FromArgb(220, 208, 176);

            float genislik = 747f;
            decimal toplamHas = urunler.Sum(u => u.StokHasGram);

            var headerBand = new ReportHeaderBand { HeightF = 248f };
            var detailBand = new DetailBand { HeightF = 20f };
            var footerBand = new ReportFooterBand { HeightF = 110f };
            Bands.AddRange(new Band[] { headerBand, detailBand, footerBand });

            // Banner
            var banner = new XRPanel
            {
                BoundsF = new RectangleF(0, 0, genislik, 108f),
                BackColor = Color.Black,
                Borders = BorderSide.All,
                BorderColor = koyuAltin,
                BorderWidth = 1.8f
            };
            banner.Controls.Add(new XRPictureBox
            {
                BoundsF = new RectangleF(14, 9, 102, 88),
                Sizing = ImageSizeMode.ZoomImage,
                Borders = BorderSide.None,
                ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource(new Bitmap(AltinGorselDeposu.LogoGetir()))
            });
            banner.Controls.Add(Lbl("KEKLİK KUYUMCULUK — GÜN SONU Z-RAPORU", 132, 18, 430, 26, new DXFont("Georgia", 14.5f, DXFontStyle.Bold), sampanyaAltin));
            banner.Controls.Add(Lbl($"Zihni Keklik  •  İzzetpaşa Camii Pasajı No: 82/A Elazığ  •  Tel: 0532 516 44 23", 132, 48, 430, 18, new DXFont("Segoe UI", 8.2f), Color.LightGray));
            banner.Controls.Add(Lbl($"Rapor Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm:ss}   •   Yetkili: {yetkili}", 132, 70, 430, 18, new DXFont("Segoe UI Semibold", 8.2f), Color.White));
            banner.Controls.Add(Lbl("YÖNETİCİ\nZ-RAPORU", 575, 22, 158, 60, new DXFont("Segoe UI", 12f, DXFontStyle.Bold), sampanyaAltin, TextAlignment.MiddleRight, true));
            headerBand.Controls.Add(banner);

            // 4 KPI Kutusu
            var kutular = new (string Baslik, string Deger)[]
            {
                ("GÜNLÜK SATIŞ CİROSU", $"{ozet.BugunkuSatisCirosu:N2} ₺"),
                ("BOZDURMA (ALIŞ)", $"{ozet.BugunkuBozdurmaTutari:N2} ₺"),
                ("TAHMİNİ GÜNLÜK KÂR", $"{ozet.TahminiKar:N2} ₺"),
                ("NET HAS KASA (24K)", $"{toplamHas:N2} gr")
            };

            float kw = (genislik - 30f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                var p = new XRPanel
                {
                    BoundsF = new RectangleF(i * (kw + 10f), 124f, kw, 76f),
                    BackColor = fildisiZemin,
                    Borders = BorderSide.All,
                    BorderColor = koyuAltin
                };
                p.Controls.Add(Lbl(kutular[i].Baslik, 8, 10, kw - 16, 18, new DXFont("Segoe UI Semibold", 7.4f), koyuAltin, TextAlignment.MiddleCenter));
                p.Controls.Add(Lbl(kutular[i].Deger, 8, 34, kw - 16, 30, new DXFont("Segoe UI", 12f, DXFontStyle.Bold), safSiyah, TextAlignment.MiddleCenter));
                headerBand.Controls.Add(p);
            }

            headerBand.Controls.Add(Lbl("GÜNÜN SATIŞ & BOZDURMA İŞLEMLERİ", 0, 216, genislik, 22, new DXFont("Segoe UI Semibold", 9.6f), safSiyah));

            // İşlemler Tablosu
            var bugunList = satislar.Take(25).ToList();
            float[] sw = { 130f, 108f, 105f, 155f, 92f, 157f };
            string[] baslik = { "Fiş No", "Tarih / Saat", "İşlem Türü", "Müşteri", "Ödeme", "Genel Toplam" };

            var tablo = new XRTable
            {
                BoundsF = new RectangleF(0, 0, genislik, 32f + bugunList.Count * 28f),
                Borders = BorderSide.All,
                BorderColor = yumusakKenar
            };

            var hr = new XRTableRow { HeightF = 32f, BackColor = safSiyah, ForeColor = sampanyaAltin };
            for (int i = 0; i < baslik.Length; i++)
                hr.Cells.Add(new XRTableCell { Text = baslik[i], WidthF = sw[i], Font = new DXFont("Segoe UI Semibold", 8.5f), Padding = new PaddingInfo(6, 6, 4, 4), TextAlignment = i == 5 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft });
            tablo.Rows.Add(hr);

            for (int r = 0; r < bugunList.Count; r++)
            {
                var s = bugunList[r];
                var row = new XRTableRow { HeightF = 28f, BackColor = r % 2 == 1 ? fildisiZemin : Color.White, ForeColor = safSiyah };
                string[] vals = { s.FisNo, s.Tarih.ToString("dd.MM.yyyy HH:mm"), s.IslemTuruMetni, s.MusteriAdi, s.OdemeYontemiMetni, $"{s.GenelToplam:N2} ₺" };
                for (int i = 0; i < vals.Length; i++)
                    row.Cells.Add(new XRTableCell { Text = vals[i], WidthF = sw[i], Font = new DXFont("Segoe UI", 8.5f, i == 5 ? DXFontStyle.Bold : DXFontStyle.Regular), Padding = new PaddingInfo(6, 6, 4, 4), TextAlignment = i == 5 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft });
                tablo.Rows.Add(row);
            }

            detailBand.HeightF = tablo.HeightF + 16f;
            detailBand.Controls.Add(tablo);

            // Alt özet & imza
            var kritik = urunler.Where(u => u.StokKritikMi).ToList();
            string kritikMetin = kritik.Count > 0
                ? "⚠ Kritik Stoklar: " + string.Join(", ", kritik.Select(k => $"{k.Ad} ({k.StokMiktari:N0} {k.Birim})"))
                : "✓ Tüm altın stokları güvenli seviyede.";

            footerBand.Controls.Add(Lbl($"Kasa Toplam Envanter Değeri: {ozet.ToplamStokDegeri:N0} ₺   •   {kritikMetin}", 0, 12, genislik, 22, new DXFont("Segoe UI Semibold", 8.6f), safSiyah));
            footerBand.Controls.Add(new XRLine { BoundsF = new RectangleF(0, 46, genislik, 2), ForeColor = yumusakKenar });
            footerBand.Controls.Add(Lbl("Kasa Sorumlusu İmza: ______________________", 0, 62, 340, 22, new DXFont("Segoe UI", 8.8f), safSiyah));
            footerBand.Controls.Add(Lbl("Mağaza Yetkilisi (Zihni Keklik): ______________________", 387, 62, 360, 22, new DXFont("Segoe UI", 8.8f), safSiyah, TextAlignment.TopRight));
        }

        private static XRLabel Lbl(string t, float x, float y, float w, float h, DXFont f, Color c, TextAlignment align = TextAlignment.TopLeft, bool multi = false)
            => new XRLabel { Text = t, BoundsF = new RectangleF(x, y, w, h), Font = f, ForeColor = c, TextAlignment = align, Multiline = multi, Borders = BorderSide.None, BackColor = Color.Transparent };
    }
}
