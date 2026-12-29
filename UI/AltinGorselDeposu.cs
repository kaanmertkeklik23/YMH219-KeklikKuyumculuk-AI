using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace AureliaAI_Kuyumculuk.UI
{
    /// <summary>
    /// Keklik Kuyumculuk logosunu, gerçek stüdyo altın fotoğraflarını ve 3D metalik sarrafiye sikke görsellerini
    /// yüksek çözünürlükte yönetip önbelleğe alan görsel deposu.
    /// </summary>
    public static class AltinGorselDeposu
    {
        private static readonly Dictionary<string, Image> _hamOnbellek = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Image> _boyutluOnbellek = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static Image _logo;

        private static string AssetsKlasoru => Path.Combine(AppContext.BaseDirectory, "Assets");

        public static Image LogoGetir()
        {
            if (_logo != null) return _logo;
            string yol = Path.Combine(AssetsKlasoru, "keklik_logo.png");
            if (File.Exists(yol))
            {
                using var fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                _logo = Image.FromStream(fs);
                return _logo;
            }
            return AltinGorseliGetir("HAS", 120);
        }

        public static Image AltinGorseliGetir(string kod, int boyut = 64)
        {
            string temizKod = (kod ?? "GRAM").Trim().ToUpperInvariant();
            string anahtar = $"{temizKod}_{boyut}";
            if (_boyutluOnbellek.TryGetValue(anahtar, out var mevcut)) return mevcut;

            Image ham = HamGorselGetir(temizKod);
            var hedef = new Bitmap(boyut, boyut);
            using (var g = Graphics.FromImage(hedef))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                using var path = YuvarlakYol(new Rectangle(1, 1, boyut - 2, boyut - 2), Math.Max(8, boyut / 7));
                g.SetClip(path);
                g.DrawImage(ham, new Rectangle(1, 1, boyut - 2, boyut - 2));
                g.ResetClip();

                using var altinKalem = new Pen(Color.FromArgb(205, 224, 178, 72), 1.6f);
                g.DrawPath(altinKalem, path);
            }

            _boyutluOnbellek[anahtar] = hedef;
            return hedef;
        }

        private static Image HamGorselGetir(string kod)
        {
            if (_hamOnbellek.TryGetValue(kod, out var cached)) return cached;

            string dosyaYolu = Path.Combine(AssetsKlasoru, $"{kod}.png");
            if (File.Exists(dosyaYolu))
            {
                using var fs = new FileStream(dosyaYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var tmp = Image.FromStream(fs);
                var kopya = new Bitmap(tmp);
                _hamOnbellek[kod] = kopya;
                return kopya;
            }

            // Sarrafiye altın türleri (Çeyrek, Yarım, Tam, Cumhuriyet, Reşat) için ultra net 3D metalik Darphane sikke stüdyo çizimi
            Bitmap uretilen = kod switch
            {
                "CEYREK" => SarrafiyeSikkeCiz("ÇEYREK", "22K • 1.75 GR", kulpVar: true, capOran: 0.74f, renkTon: 0),
                "YARIM" => SarrafiyeSikkeCiz("YARIM", "22K • 3.50 GR", kulpVar: true, capOran: 0.78f, renkTon: 1),
                "TAM" => SarrafiyeSikkeCiz("TAM", "ZİYNET • 7.01 GR", kulpVar: true, capOran: 0.81f, renkTon: 2),
                "CUMHURIYET" => SarrafiyeSikkeCiz("ATA", "CUMHURİYET", kulpVar: false, capOran: 0.83f, renkTon: 3),
                "RESAT" => SarrafiyeSikkeCiz("REŞAT", "OSMANLI 22K", kulpVar: false, capOran: 0.81f, renkTon: 4),
                _ => SarrafiyeSikkeCiz(kod, "24 AYAR", kulpVar: false, capOran: 0.78f, renkTon: 0)
            };

            _hamOnbellek[kod] = uretilen;
            return uretilen;
        }

        private static Bitmap SarrafiyeSikkeCiz(string anaYazi, string altYazi, bool kulpVar, float capOran, int renkTon)
        {
            const int s = 220;
            var bmp = new Bitmap(s, s);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            // Siyah kadife radyal stüdyo ışığı arka planı
            using (var bgPath = new GraphicsPath())
            {
                bgPath.AddEllipse(-30, -30, s + 60, s + 60);
                using var bgBrush = new PathGradientBrush(bgPath)
                {
                    CenterColor = Color.FromArgb(46, 38, 22),
                    SurroundColors = new[] { Color.FromArgb(12, 14, 19) }
                };
                g.FillRectangle(bgBrush, 0, 0, s, s);
            }

            float cap = s * capOran;
            float cx = s / 2f;
            float cy = kulpVar ? (s / 2f) + 12f : (s / 2f);
            float r = cap / 2f;

            // Zemin gölgesi
            using (var golgeBrush = new SolidBrush(Color.FromArgb(130, 0, 0, 0)))
            {
                g.FillEllipse(golgeBrush, cx - r + 5, cy - r + 10, cap, cap);
            }

            // Üst altın kulp (Çeyrek / Yarım / Tam ziynet için otantik detay)
            if (kulpVar)
            {
                float kw = 24f, kh = 28f;
                using var kulpKalem = new Pen(Color.FromArgb(245, 206, 96), 5f);
                g.DrawEllipse(kulpKalem, cx - kw / 2f, cy - r - kh + 10f, kw, kh);
                using var parlakKalem = new Pen(Color.FromArgb(255, 245, 190), 1.6f);
                g.DrawEllipse(parlakKalem, cx - kw / 2f + 1f, cy - r - kh + 11f, kw - 2f, kh - 2f);
            }

            // Sikke ana 3D metalik altın gövdesi
            var sikkeRect = new RectangleF(cx - r, cy - r, cap, cap);
            Color cAcik = renkTon == 3 ? Color.FromArgb(255, 238, 158) : Color.FromArgb(255, 243, 175);
            Color cOrta = renkTon == 4 ? Color.FromArgb(228, 174, 48) : Color.FromArgb(236, 188, 62);
            Color cKoyu = Color.FromArgb(148, 102, 16);

            using (var grad = new LinearGradientBrush(sikkeRect, cAcik, cKoyu, 42f))
            {
                var blend = new ColorBlend(4)
                {
                    Colors = new[] { cAcik, cOrta, Color.FromArgb(252, 224, 128), cKoyu },
                    Positions = new[] { 0f, 0.35f, 0.62f, 1f }
                };
                grad.InterpolationColors = blend;
                g.FillEllipse(grad, sikkeRect);
            }

            // Tırtıklı darphane kenar çemberi
            using (var disRim = new Pen(Color.FromArgb(255, 244, 195), 3f))
                g.DrawEllipse(disRim, sikkeRect);

            using (var tirtikPen = new Pen(Color.FromArgb(145, 96, 14), 2.2f) { DashStyle = DashStyle.Dot })
                g.DrawEllipse(tirtikPen, cx - r + 6f, cy - r + 6f, cap - 12f, cap - 12f);

            // İç oyma madalyon çemberi
            float r2 = r - 15f;
            var icRect = new RectangleF(cx - r2, cy - r2, r2 * 2f, r2 * 2f);
            using (var icGrad = new LinearGradientBrush(icRect, Color.FromArgb(182, 132, 28), Color.FromArgb(250, 218, 114), 135f))
                g.FillEllipse(icGrad, icRect);

            using (var icRim = new Pen(Color.FromArgb(255, 236, 158), 1.8f))
                g.DrawEllipse(icRim, icRect);

            // Çelenk yıldız noktaları
            using (var yildizBrush = new SolidBrush(Color.FromArgb(255, 244, 192)))
            {
                for (int i = 0; i < 16; i++)
                {
                    double aci = i * (Math.PI * 2.0 / 16.0);
                    float px = cx + (float)Math.Cos(aci) * (r - 10f);
                    float py = cy + (float)Math.Sin(aci) * (r - 10f);
                    g.FillEllipse(yildizBrush, px - 1.8f, py - 1.8f, 3.6f, 3.6f);
                }
            }

            // Üst parlak cam yansıması (Specular sheen)
            using (var sheenPath = new GraphicsPath())
            {
                sheenPath.AddEllipse(cx - r * 0.72f, cy - r * 0.78f, cap * 0.65f, cap * 0.34f);
                using var sheenBrush = new SolidBrush(Color.FromArgb(55, 255, 255, 240));
                g.FillPath(sheenBrush, sheenPath);
            }

            // Kabartma Sikke Metni (çember çapına orantılı, asla taşmaz)
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            float fontBoyut = anaYazi.Length >= 6 ? 11.5f : (anaYazi.Length >= 5 ? 13.0f : 16.5f);
            using var fAna = new Font("Georgia", fontBoyut, FontStyle.Bold);
            using var fAlt = new Font("Segoe UI Semibold", 7.2f);

            // Kabartma gölgesi
            g.DrawString(anaYazi, fAna, new SolidBrush(Color.FromArgb(115, 76, 8)), new RectangleF(cx - r2 + 1, cy - 22 + 1, r2 * 2, 26), sf);
            g.DrawString(anaYazi, fAna, new SolidBrush(Color.FromArgb(255, 248, 212)), new RectangleF(cx - r2, cy - 22, r2 * 2, 26), sf);

            g.DrawString("★ ★ ★", new Font("Segoe UI", 8.0f), new SolidBrush(Color.FromArgb(255, 242, 180)), new RectangleF(cx - r2, cy + 4, r2 * 2, 16), sf);
            g.DrawString(altYazi, fAlt, new SolidBrush(Color.FromArgb(95, 58, 6)), new RectangleF(cx - r2, cy + 20, r2 * 2, 18), sf);

            // Dış altın çerçeve
            using var cerceve = new Pen(Color.FromArgb(212, 175, 55), 3f);
            g.DrawRectangle(cerceve, 2, 2, s - 5, s - 5);

            return bmp;
        }

        private static GraphicsPath YuvarlakYol(Rectangle rect, int r)
        {
            int d = r * 2;
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
