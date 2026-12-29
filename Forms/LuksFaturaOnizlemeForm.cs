using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraEditors;
using QRCoder;

namespace AureliaAI_Kuyumculuk.Forms
{
    /// <summary>
    /// Filigransız, kırmızı değerlendirme uyarısız, yüksek çözünürlüklü KEKLİK KUYUMCULUK — Zihni Keklik
    /// Lüks Fatura & Gün Sonu Z-Raporu Önizleme, Yazdırma (Print / Print to PDF) ve PNG Kaydetme Ekranı.
    /// </summary>
    public sealed class LuksFaturaOnizlemeForm : XtraForm
    {
        private readonly Bitmap _belgeGoruntu;
        private readonly string _varsayilanDosyaAdi;
        private readonly Action _xtraReportAcAksiyonu;

        public LuksFaturaOnizlemeForm(string pencereBasligi, Bitmap belgeGoruntu, string varsayilanDosyaAdi, Action xtraReportAcAksiyonu = null)
        {
            _belgeGoruntu = belgeGoruntu;
            _varsayilanDosyaAdi = varsayilanDosyaAdi;
            _xtraReportAcAksiyonu = xtraReportAcAksiyonu;

            Text = pencereBasligi;
            Size = new Size(TemaPaleti.S(960), TemaPaleti.S(860));
            StartPosition = FormStartPosition.CenterParent;
            BackColor = TemaPaleti.ArkaPlan;

            ArayuzOlustur();
        }

        private void ArayuzOlustur()
        {
            var ustBar = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14), TemaPaleti.S(8), TemaPaleti.S(14), TemaPaleti.S(8)), ustVurgu: true, vurguRengi: TemaPaleti.AltinParlak);
            ustBar.Dock = DockStyle.Top;
            ustBar.Height = TemaPaleti.S(58);

            var lbl = TemaPaleti.BaslikEtiketi("KEKLİK KUYUMCULUK — BELGE ÖNİZLEME", 10.2f);
            lbl.Dock = DockStyle.Left;
            ustBar.Controls.Add(lbl);

            var akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = TemaPaleti.S(540),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, TemaPaleti.S(2), 0, 0)
            };

            var btnYazdir = TemaPaleti.AltinButonOlustur("Yazdır / PDF Al", 150, 34);
            btnYazdir.Margin = new Padding(TemaPaleti.S(8), 0, 0, 0);
            btnYazdir.Click += (_, _) => Yazdir();

            var btnPng = TemaPaleti.IkincilButonOlustur("PNG Kaydet", TemaPaleti.Yesil, 126, 34);
            btnPng.Margin = new Padding(TemaPaleti.S(8), 0, 0, 0);
            btnPng.Click += (_, _) => PngKaydet();

            akis.Controls.Add(btnYazdir);
            akis.Controls.Add(btnPng);

            if (_xtraReportAcAksiyonu != null)
            {
                var btnDx = TemaPaleti.IkincilButonOlustur("DevExpress XtraReport", TemaPaleti.Altin, 175, 34);
                btnDx.Click += (_, _) => _xtraReportAcAksiyonu.Invoke();
                akis.Controls.Add(btnDx);
            }

            ustBar.Controls.Add(akis);

            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(18, 19, 25),
                Padding = new Padding(TemaPaleti.S(24))
            };

            var pb = new PictureBox
            {
                Image = _belgeGoruntu,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                Width = TemaPaleti.S(780),
                Height = (int)(TemaPaleti.S(780) * ((float)_belgeGoruntu.Height / Math.Max(1, _belgeGoruntu.Width)))
            };
            scroll.Controls.Add(pb);
            scroll.Resize += (_, _) =>
            {
                pb.Left = Math.Max(TemaPaleti.S(20), (scroll.ClientSize.Width - pb.Width) / 2);
                pb.Top = TemaPaleti.S(16);
            };
            pb.Left = TemaPaleti.S(48);
            pb.Top = TemaPaleti.S(16);

            Controls.Add(scroll);
            Controls.Add(ustBar);
        }

        private void Yazdir()
        {
            using var pd = new PrintDocument { DocumentName = _varsayilanDosyaAdi };
            pd.PrintPage += (_, e) =>
            {
                var area = e.MarginBounds;
                float ratio = Math.Min((float)area.Width / _belgeGoruntu.Width, (float)area.Height / _belgeGoruntu.Height);
                int w = (int)(_belgeGoruntu.Width * ratio);
                int h = (int)(_belgeGoruntu.Height * ratio);
                int x = area.X + (area.Width - w) / 2;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(_belgeGoruntu, new Rectangle(x, area.Y, w, h));
            };

            using var dlg = new PrintDialog { Document = pd, UseEXDialog = true };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                pd.Print();
                XtraMessageBox.Show("Belge yazıcıya / PDF sürücüsüne gönderildi.", "Yazdırma Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void PngKaydet()
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Belgeyi Yüksek Kalite Görsel Olarak Kaydet",
                Filter = "PNG Görseli (*.png)|*.png",
                FileName = $"{_varsayilanDosyaAdi}.png"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            _belgeGoruntu.Save(sfd.FileName, ImageFormat.Png);
            XtraMessageBox.Show($"Belge başarıyla kaydedildi:\n{sfd.FileName}", "Kayıt Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _belgeGoruntu?.Dispose();
            base.Dispose(disposing);
        }

        // ═══════════════════════════════════════════════════════════════
        // YÜKSEK ÇÖZÜNÜRLÜKLÜ (1240×1754 A4) FİLİGRANSIZ FATURA ÇİZİCİ
        // ═══════════════════════════════════════════════════════════════
        public static Bitmap FaturaGorseliCiz(Satis satis, AiAyarlari magaza)
        {
            const int W = 1240;
            const int H = 1660;
            var bmp = new Bitmap(W, H);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            Color safSiyah = Color.FromArgb(14, 15, 20);
            Color antrasit = Color.FromArgb(34, 36, 46);
            Color sampanya = Color.FromArgb(216, 178, 78);
            Color koyuAltin = Color.FromArgb(166, 126, 34);
            Color fildisi = Color.FromArgb(250, 248, 242);
            Color kenar = Color.FromArgb(218, 206, 174);
            Color soluk = Color.FromArgb(105, 110, 122);
            Color yesil = Color.FromArgb(42, 184, 112);
            Color kirmizi = Color.FromArgb(224, 88, 88);

            g.Clear(Color.White);

            // Zarif çift dış altın sayfa çerçevesi
            using (var disPen = new Pen(koyuAltin, 2.5f)) g.DrawRectangle(disPen, 28, 28, W - 56, H - 56);
            using (var icPen = new Pen(kenar, 1f)) g.DrawRectangle(icPen, 35, 35, W - 70, H - 70);

            int m = 64;
            int cw = W - m * 2;
            bool satisMi = satis.IslemTuru == IslemTuru.Satis;

            decimal toplamHas = 0m;
            foreach (var k in satis.Kalemler) toplamHas += k.Miktar * HasKatsayi(k.AltinKodu, k.Ayar);
            toplamHas = Math.Round(toplamHas, 3);

            // 1) Siyah Kadife Üst Kurumsal Banner + Gerçek Logo
            var banner = new Rectangle(m, 64, cw, 194);
            using (var bBg = new LinearGradientBrush(banner, Color.Black, Color.FromArgb(22, 21, 20), 0f))
                g.FillRectangle(bBg, banner);
            using (var bPen = new Pen(koyuAltin, 2.5f)) g.DrawRectangle(bPen, banner);

            var logo = AltinGorselDeposu.LogoGetir();
            g.DrawImage(logo, banner.X + 20, banner.Y + 14, 166, 166);

            using (var div = new Pen(koyuAltin, 2f)) g.DrawLine(div, banner.X + 206, banner.Y + 28, banner.X + 206, banner.Bottom - 28);

            using var fMarka = new Font("Georgia", 34f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var fAltMarka = new Font("Segoe UI Semibold", 15f, GraphicsUnit.Pixel);
            using var fAdres = new Font("Segoe UI", 13.5f, GraphicsUnit.Pixel);
            using var bAltin = new SolidBrush(sampanya);
            using var bKrem = new SolidBrush(Color.FromArgb(238, 226, 194));
            using var bGri = new SolidBrush(Color.FromArgb(190, 194, 204));

            g.DrawString("KEKLİK KUYUMCULUK", fMarka, bAltin, banner.X + 224, banner.Y + 26);
            g.DrawString("ZİHNİ KEKLİK   •   ELAZIĞ KUYUMCULAR ESNAF ODASI", fAltMarka, bKrem, banner.X + 226, banner.Y + 74);
            g.DrawString($"{magaza?.MagazaAdres ?? "İzzetpaşa Mah. Hürriyet Cad. İzzetpaşa Camii Pasajı No: 82/A, Elazığ"}\nTel: {magaza?.MagazaTelefon ?? "0532 516 44 23"}  •  Instagram: @keklikkuyumculuk  •  Pzt–Cmt 09:00–18:00",
                fAdres, bGri, new RectangleF(banner.X + 226, banner.Y + 106, 560, 74));

            // Sağ Belge Rozeti
            var rozet = new Rectangle(banner.Right - 306, banner.Y + 26, 282, 142);
            using (var rBg = new SolidBrush(Color.FromArgb(24, 25, 32))) g.FillRectangle(rBg, rozet);
            using (var rPen = new Pen(koyuAltin, 1.6f)) g.DrawRectangle(rPen, rozet);

            var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(satisMi ? "SATIŞ FATURASI" : "BOZDURMA MAKBUZU", new Font("Segoe UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel),
                new SolidBrush(satisMi ? yesil : kirmizi), new Rectangle(rozet.X, rozet.Y + 14, rozet.Width, 34), sfC);
            g.DrawString(satisMi ? "AYAR & ORİJİNALLİK BELGESİ" : "SARRAFİYE / HURDA ALIM BELGESİ", new Font("Segoe UI Semibold", 11.5f, GraphicsUnit.Pixel),
                bAltin, new Rectangle(rozet.X, rozet.Y + 50, rozet.Width, 22), sfC);
            using (var rp = new Pen(Color.FromArgb(84, 70, 40), 1.5f)) g.DrawLine(rp, rozet.X + 24, rozet.Y + 82, rozet.Right - 24, rozet.Y + 82);
            g.DrawString(satis.FisNo, new Font("Consolas", 19f, FontStyle.Bold, GraphicsUnit.Pixel), Brushes.White,
                new Rectangle(rozet.X, rozet.Y + 92, rozet.Width, 36), sfC);

            // Altın dekoratif çizgi
            using (var goldLine = new Pen(sampanya, 3.5f)) g.DrawLine(goldLine, m, 268, W - m, 268);

            // 2) Çift Sütunlu Müşteri & Belge Bilgi Kartları
            int y = 290;
            int cardW = (cw - 24) / 2;
            int cardH = 166;
            var cSol = new Rectangle(m, y, cardW, cardH);
            var cSag = new Rectangle(m + cardW + 24, y, cardW, cardH);

            using (var fildisiBr = new SolidBrush(fildisi))
            using (var kPen = new Pen(kenar, 1.5f))
            {
                g.FillRectangle(fildisiBr, cSol); g.DrawRectangle(kPen, cSol);
                g.FillRectangle(fildisiBr, cSag); g.DrawRectangle(kPen, cSag);
            }
            using (var aBr = new SolidBrush(koyuAltin)) g.FillRectangle(aBr, cSol.X, cSol.Y, 7, cardH);
            using (var sBr = new SolidBrush(safSiyah)) g.FillRectangle(sBr, cSag.X, cSag.Y, 7, cardH);

            using var fKucukBaslik = new Font("Segoe UI Semibold", 13.5f, GraphicsUnit.Pixel);
            using var fMusteri = new Font("Georgia", 23f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var fNormal = new Font("Segoe UI", 15.5f, GraphicsUnit.Pixel);
            using var fBold = new Font("Segoe UI Semibold", 15.5f, GraphicsUnit.Pixel);
            using var bKoyuAltin = new SolidBrush(koyuAltin);
            using var bSiyah = new SolidBrush(safSiyah);
            using var bSoluk = new SolidBrush(soluk);

            g.DrawString("SAYIN MÜŞTERİ", fKucukBaslik, bKoyuAltin, cSol.X + 24, cSol.Y + 16);
            g.DrawString(satis.MusteriAdi, fMusteri, bSiyah, cSol.X + 24, cSol.Y + 44);
            g.DrawString($"Telefon : {(string.IsNullOrWhiteSpace(satis.MusteriTelefon) ? "-" : satis.MusteriTelefon)}\nNot        : {(string.IsNullOrWhiteSpace(satis.Aciklama) ? "Standart mağaza teslimi" : satis.Aciklama)}",
                fNormal, new SolidBrush(antrasit), new RectangleF(cSol.X + 24, cSol.Y + 92, cardW - 40, 64));

            g.DrawString("BELGE & İŞLEM DETAYLARI", fKucukBaslik, bKoyuAltin, cSag.X + 24, cSag.Y + 16);
            string[] kLabels = { "Tarih / Saat:", "Ödeme Şekli:", "Net Has Karşılığı:", "Yetkili Kasiyer:" };
            string[] kVals = { satis.Tarih.ToString("dd.MM.yyyy  HH:mm:ss"), satis.OdemeYontemiMetni, $"{toplamHas:N3} gr (24K Has)", satis.KasiyerAdi };
            var sfSag = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            var sfSol = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < 4; i++)
            {
                int ry = cSag.Y + 46 + i * 28;
                g.DrawString(kLabels[i], fBold, bSoluk, new Rectangle(cSag.X + 24, ry, 190, 26), sfSol);
                g.DrawString(kVals[i], fBold, bSiyah, new Rectangle(cSag.X + 215, ry, cardW - 238, 26), sfSag);
            }

            // 3) 8 Sütunlu Lüks Kalem Tablosu
            y += cardH + 28;
            int[] cols = { 44, 290, 74, 128, 114, 154, 134, 174 };
            string[] heads = { "#", "Altın / Ürün Türü", "Ayar", "Miktar", "Has (gr)", "Birim Kur", "İşçilik", "Toplam Tutar" };

            int headH = 50;
            using (var hBr = new SolidBrush(safSiyah)) g.FillRectangle(hBr, m, y, cw, headH);
            int cx = m;
            for (int i = 0; i < heads.Length; i++)
            {
                var align = i == 0 || i == 2 ? sfC : (i >= 3 ? sfSag : sfSol);
                g.DrawString(heads[i], new Font("Segoe UI Semibold", 15f, GraphicsUnit.Pixel), bAltin, new Rectangle(cx + 8, y, cols[i] - 16, headH), align);
                cx += cols[i];
            }
            y += headH;

            int rowH = 48;
            using var rowPen = new Pen(kenar, 1.2f);
            for (int r = 0; r < satis.Kalemler.Count; r++)
            {
                var k = satis.Kalemler[r];
                var rowRect = new Rectangle(m, y, cw, rowH);
                using (var rBr = new SolidBrush(r % 2 == 1 ? fildisi : Color.White)) g.FillRectangle(rBr, rowRect);
                g.DrawRectangle(rowPen, rowRect);

                decimal kHas = Math.Round(k.Miktar * HasKatsayi(k.AltinKodu, k.Ayar), 2);
                string mik = k.Birim == "Adet" ? $"{k.Miktar:N0} Adet" : $"{k.Miktar:N2} gr";
                string isc = k.IscilikTutari > 0 ? $"{k.IscilikTutari:N2} ₺" : "-";
                string[] vals = { (r + 1).ToString(), k.AltinAdi, $"{k.Ayar}K", mik, $"{kHas:N2} gr", $"{k.BirimFiyat:N2} ₺", isc, $"{k.GenelTutar:N2} ₺" };

                cx = m;
                for (int i = 0; i < vals.Length; i++)
                {
                    var align = i == 0 || i == 2 ? sfC : (i >= 3 ? sfSag : sfSol);
                    g.DrawString(vals[i], i == 7 ? fBold : fNormal, bSiyah, new Rectangle(cx + 8, y, cols[i] - 16, rowH), align);
                    cx += cols[i];
                }
                y += rowH;
            }

            // 4) Alt Bölüm: Çift Gerçek QR Kod + Lüks Toplam Özeti
            y = Math.Max(y + 34, 880);
            int qrCardW = 248, qrCardH = 244;

            using (var qr1Bmp = QrUret($"KEKLIK-KUYUMCULUK|FIS:{satis.FisNo}|TUR:{satis.IslemTuru}|TARIH:{satis.Tarih:yyyyMMddHHmm}|TUTAR:{satis.GenelToplam:F2}TL"))
            using (var qr2Bmp = QrUret("https://www.instagram.com/keklikkuyumculuk/"))
            {
                var q1Rect = new Rectangle(m, y, qrCardW, qrCardH);
                var q2Rect = new Rectangle(m + qrCardW + 20, y, qrCardW, qrCardH);
                using (var fb = new SolidBrush(fildisi)) { g.FillRectangle(fb, q1Rect); g.FillRectangle(fb, q2Rect); }
                using (var kp = new Pen(kenar, 1.5f)) g.DrawRectangle(kp, q1Rect);
                using (var ap = new Pen(koyuAltin, 1.8f)) g.DrawRectangle(ap, q2Rect);

                g.DrawImage(qr1Bmp, q1Rect.X + 44, q1Rect.Y + 18, 160, 160);
                g.DrawString("DİJİTAL BELGE DOĞRULAMA\nKeklik Kuyumculuk ERP", new Font("Segoe UI Semibold", 12.8f, GraphicsUnit.Pixel), bSoluk,
                    new Rectangle(q1Rect.X + 6, q1Rect.Y + 184, qrCardW - 12, 50), sfC);

                g.DrawImage(qr2Bmp, q2Rect.X + 44, q2Rect.Y + 18, 160, 160);
                g.DrawString("INSTAGRAM'DA TAKİP ET\n@keklikkuyumculuk", new Font("Segoe UI Semibold", 13f, GraphicsUnit.Pixel), bKoyuAltin,
                    new Rectangle(q2Rect.X + 6, q2Rect.Y + 184, qrCardW - 12, 50), sfC);
            }

            // Sağ Lüks Toplam Özeti
            int ozX = m + qrCardW * 2 + 48;
            int ozW = (W - m) - ozX;
            var ozRect = new Rectangle(ozX, y, ozW, qrCardH);
            using (var fb = new SolidBrush(fildisi)) g.FillRectangle(fb, ozRect);
            using (var ap = new Pen(koyuAltin, 1.8f)) g.DrawRectangle(ap, ozRect);

            string[] oLbl = { "Ara Toplam:", "Toplam İşçilik / Hizmet:", "İndirim:", "Net Has Altın Karşılığı:" };
            string[] oVal = { $"{satis.AraToplam:N2} ₺", $"{satis.ToplamIscilik:N2} ₺", satis.IndirimTutari > 0 ? $"-{satis.IndirimTutari:N2} ₺" : "0,00 ₺", $"{toplamHas:N3} gr (24K)" };
            for (int i = 0; i < 4; i++)
            {
                int ry = ozRect.Y + 18 + i * 34;
                g.DrawString(oLbl[i], fNormal, new SolidBrush(antrasit), new Rectangle(ozRect.X + 20, ry, 250, 30), sfSol);
                g.DrawString(oVal[i], fBold, bSiyah, new Rectangle(ozRect.X + 270, ry, ozW - 290, 30), sfSag);
            }

            var genRect = new Rectangle(ozRect.X, ozRect.Bottom - 76, ozW, 76);
            using (var sb = new SolidBrush(safSiyah)) g.FillRectangle(sb, genRect);
            using (var sp = new Pen(sampanya, 3f)) g.DrawLine(sp, genRect.X, genRect.Y, genRect.Right, genRect.Y);
            g.DrawString("GENEL TOPLAM", new Font("Georgia", 20f, FontStyle.Bold, GraphicsUnit.Pixel), bAltin, new Rectangle(genRect.X + 20, genRect.Y, 220, genRect.Height), sfSol);
            g.DrawString($"{satis.GenelToplam:N2} ₺", new Font("Segoe UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel), Brushes.White, new Rectangle(genRect.X + 230, genRect.Y, ozW - 250, genRect.Height), sfSag);

            // Yazıyla Tutar Şeridi
            y += qrCardH + 22;
            var yzRect = new Rectangle(m, y, cw, 48);
            using (var fb = new SolidBrush(fildisi)) g.FillRectangle(fb, yzRect);
            using (var kp = new Pen(kenar, 1.5f)) g.DrawRectangle(kp, yzRect);
            g.DrawString($"Yazıyla Tutar:   Yalnız {TutariYaziyaCevir(satis.GenelToplam)}", new Font("Segoe UI Semibold", 15f, FontStyle.Italic, GraphicsUnit.Pixel),
                new SolidBrush(antrasit), new Rectangle(yzRect.X + 18, yzRect.Y, cw - 36, yzRect.Height), sfSol);

            // İmza & Kaşe
            y += 88;
            g.DrawString("KEKLİK KUYUMCULUK — YETKİLİ KAŞE & İMZA", new Font("Segoe UI Semibold", 14.5f, GraphicsUnit.Pixel), bKoyuAltin, new Rectangle(m, y, 480, 30), sfC);
            g.DrawLine(rowPen, m + 50, y + 88, m + 430, y + 88);

            g.DrawString("MÜŞTERİ — TESLİM ALAN İMZA", new Font("Segoe UI Semibold", 14.5f, GraphicsUnit.Pixel), bKoyuAltin, new Rectangle(W - m - 480, y, 480, 30), sfC);
            g.DrawLine(rowPen, W - m - 430, y + 88, W - m - 50, y + 88);

            // En Alt Kurumsal Garanti Şeridi
            var altBand = new Rectangle(m, H - 118, cw, 54);
            using (var sb = new SolidBrush(safSiyah)) g.FillRectangle(sb, altBand);
            using (var sp = new Pen(sampanya, 3f)) g.DrawLine(sp, altBand.X, altBand.Y, altBand.Right, altBand.Y);
            g.DrawString("KEKLİK KUYUMCULUK — Zihni Keklik   •   İzzetpaşa Camii Pasajı No: 82/A Elazığ   •   Tel: 0532 516 44 23   •   @keklikkuyumculuk",
                new Font("Segoe UI Semibold", 13.5f, GraphicsUnit.Pixel), bAltin, altBand, sfC);

            return bmp;
        }

        public static Bitmap ZRaporuGorseliCiz(GunlukOzetDto ozet, List<AltinUrunu> urunler, List<Satis> satislar, string yetkili)
        {
            const int W = 1240;
            const int H = 1660;
            var bmp = new Bitmap(W, H);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.White);

            Color safSiyah = Color.FromArgb(14, 15, 20);
            Color sampanya = Color.FromArgb(216, 178, 78);
            Color koyuAltin = Color.FromArgb(166, 126, 34);
            Color fildisi = Color.FromArgb(250, 248, 242);
            Color kenar = Color.FromArgb(218, 206, 174);

            using (var dp = new Pen(koyuAltin, 2.5f)) g.DrawRectangle(dp, 28, 28, W - 56, H - 56);
            int m = 64, cw = W - m * 2;
            decimal toplamHas = urunler.Sum(u => u.StokHasGram);

            var banner = new Rectangle(m, 64, cw, 176);
            using (var bb = new SolidBrush(Color.Black)) g.FillRectangle(bb, banner);
            using (var bp = new Pen(koyuAltin, 2.5f)) g.DrawRectangle(bp, banner);
            g.DrawImage(AltinGorselDeposu.LogoGetir(), banner.X + 20, banner.Y + 12, 152, 152);
            using var bAltin = new SolidBrush(sampanya);
            g.DrawString("KEKLİK KUYUMCULUK — GÜN SONU Z-RAPORU", new Font("Georgia", 26f, FontStyle.Bold, GraphicsUnit.Pixel), bAltin, banner.X + 198, banner.Y + 30);
            g.DrawString("Zihni Keklik  •  İzzetpaşa Camii Pasajı No: 82/A Elazığ  •  Tel: 0532 516 44 23", new Font("Segoe UI", 14.5f, GraphicsUnit.Pixel), Brushes.LightGray, banner.X + 200, banner.Y + 80);
            g.DrawString($"Rapor Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm:ss}   •   Yetkili: {yetkili}", new Font("Segoe UI Semibold", 14.5f, GraphicsUnit.Pixel), Brushes.White, banner.X + 200, banner.Y + 114);

            // 4 KPI Kutusu
            int y = 270;
            int kw = (cw - 36) / 4;
            var kpis = new (string B, string V)[]
            {
                ("GÜNLÜK SATIŞ CİROSU", $"{ozet.BugunkuSatisCirosu:N2} ₺"),
                ("BOZDURMA (ALIŞ)", $"{ozet.BugunkuBozdurmaTutari:N2} ₺"),
                ("TAHMİNİ GÜNLÜK KÂR", $"{ozet.TahminiKar:N2} ₺"),
                ("NET HAS KASA (24K)", $"{toplamHas:N2} gr")
            };
            var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < 4; i++)
            {
                var kr = new Rectangle(m + i * (kw + 12), y, kw, 118);
                using (var fb = new SolidBrush(fildisi)) g.FillRectangle(fb, kr);
                using (var ap = new Pen(koyuAltin, 1.8f)) g.DrawRectangle(ap, kr);
                g.DrawString(kpis[i].B, new Font("Segoe UI Semibold", 13f, GraphicsUnit.Pixel), new SolidBrush(koyuAltin), new Rectangle(kr.X + 8, kr.Y + 16, kw - 16, 26), sfC);
                g.DrawString(kpis[i].V, new Font("Georgia", 22f, FontStyle.Bold, GraphicsUnit.Pixel), new SolidBrush(safSiyah), new Rectangle(kr.X + 8, kr.Y + 52, kw - 16, 48), sfC);
            }

            // İşlem Tablosu
            y += 150;
            g.DrawString("GÜNÜN SATIŞ VE BOZDURMA İŞLEMLERİ", new Font("Segoe UI Semibold", 17f, GraphicsUnit.Pixel), new SolidBrush(safSiyah), m, y);
            y += 38;
            int[] cols = { 210, 175, 165, 220, 142, 200 };
            string[] heads = { "Fiş No", "Tarih / Saat", "İşlem Türü", "Müşteri", "Ödeme", "Genel Toplam" };
            using (var sb = new SolidBrush(safSiyah)) g.FillRectangle(sb, m, y, cw, 46);
            int cx = m;
            var sfSol = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            var sfSag = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < heads.Length; i++)
            {
                g.DrawString(heads[i], new Font("Segoe UI Semibold", 14.5f, GraphicsUnit.Pixel), bAltin, new Rectangle(cx + 8, y, cols[i] - 16, 46), i == 5 ? sfSag : sfSol);
                cx += cols[i];
            }
            y += 46;

            using var rp = new Pen(kenar, 1.2f);
            foreach (var s in satislar.Take(16))
            {
                var rr = new Rectangle(m, y, cw, 42);
                using (var rb = new SolidBrush(fildisi)) g.FillRectangle(rb, rr);
                g.DrawRectangle(rp, rr);
                string[] vals = { s.FisNo, s.Tarih.ToString("dd.MM.yyyy HH:mm"), s.IslemTuruMetni, s.MusteriAdi, s.OdemeYontemiMetni, $"{s.GenelToplam:N2} ₺" };
                cx = m;
                for (int i = 0; i < vals.Length; i++)
                {
                    g.DrawString(vals[i], i == 5 ? new Font("Segoe UI Semibold", 14.5f, GraphicsUnit.Pixel) : new Font("Segoe UI", 14f, GraphicsUnit.Pixel), new SolidBrush(safSiyah), new Rectangle(cx + 8, y, cols[i] - 16, 42), i == 5 ? sfSag : sfSol);
                    cx += cols[i];
                }
                y += 42;
            }

            var altBand = new Rectangle(m, H - 118, cw, 54);
            using (var sb = new SolidBrush(safSiyah)) g.FillRectangle(sb, altBand);
            g.DrawString($"Kasa Envanter Değeri: {ozet.ToplamStokDegeri:N0} ₺   •   KEKLİK KUYUMCULUK — @keklikkuyumculuk", new Font("Segoe UI Semibold", 14f, GraphicsUnit.Pixel), bAltin, altBand, sfC);
            return bmp;
        }

        private static Bitmap QrUret(string metin)
        {
            using var gen = new QRCodeGenerator();
            using var data = gen.CreateQrCode(metin, QRCodeGenerator.ECCLevel.M);
            using var qr = new QRCode(data);
            return qr.GetGraphic(8, Color.FromArgb(14, 15, 20), Color.White, true);
        }

        private static decimal HasKatsayi(string kod, int ayar) => (kod ?? "").ToUpperInvariant() switch
        {
            "HAS" => 1.000m, "GRAM" => 0.995m, "BILEZIK22" => 0.916m, "TAKI18" => 0.750m, "TAKI14" => 0.585m,
            "CEYREK" => 1.607m, "YARIM" => 3.214m, "TAM" => 6.428m, "CUMHURIYET" => 6.615m, "RESAT" => 6.600m,
            _ => ayar / 24m
        };

        private static string TutariYaziyaCevir(decimal tutar)
        {
            long lira = (long)Math.Floor(Math.Abs(tutar));
            int kurus = (int)Math.Round((Math.Abs(tutar) - lira) * 100m);
            string liraMetin = lira == 0 ? "Sıfır" : SayiYaziya(lira);
            return kurus > 0 ? $"{liraMetin} Türk Lirası {SayiYaziya(kurus)} Kuruştur." : $"{liraMetin} Türk Lirasıdır.";
        }

        private static string SayiYaziya(long sayi)
        {
            string[] birler = { "", "Bir", "İki", "Üç", "Dört", "Beş", "Altı", "Yedi", "Sekiz", "Dokuz" };
            string[] onlar = { "", "On", "Yirmi", "Otuz", "Kırk", "Elli", "Altmış", "Yetmiş", "Seksen", "Doksan" };
            string[] binlik = { "", "Bin", "Milyon", "Milyar" };
            var parcalar = new List<string>();
            int grup = 0;
            while (sayi > 0)
            {
                int uclu = (int)(sayi % 1000);
                if (uclu > 0)
                {
                    var sb = new StringBuilder();
                    int y = uclu / 100, o = (uclu % 100) / 10, b = uclu % 10;
                    if (y > 0) sb.Append(y == 1 ? "Yüz " : $"{birler[y]} Yüz ");
                    if (o > 0) sb.Append($"{onlar[o]} ");
                    if (b > 0 && !(grup == 1 && uclu == 1)) sb.Append($"{birler[b]} ");
                    if (grup > 0) sb.Append($"{binlik[grup]} ");
                    parcalar.Insert(0, sb.ToString().Trim());
                }
                sayi /= 1000;
                grup++;
            }
            return string.Join(" ", parcalar).Trim();
        }
    }
}
