using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Models;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;

namespace AureliaAI_Kuyumculuk.UI
{
    public enum MenuIkonTuru
    {
        Vitrin,
        SatisPos,
        YapayZeka,
        StokKasa,
        GecmisMusteri,
        MusteriEkran
    }

    /// <summary>
    /// VIP Mücevherat Salonu arka planı (Bitmap önbellekli — 0 titreme, anlık sekme geçişi).
    /// </summary>
    public class LuksArkaPlanPanel : Panel
    {
        private Bitmap _arkaPlanCache;

        public LuksArkaPlanPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            DoubleBuffered = true;
            BackColor = TemaPaleti.ArkaPlan;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            _arkaPlanCache?.Dispose();
            _arkaPlanCache = null;
            Invalidate();
        }

        private void OnbellegiOlustur()
        {
            if (Width <= 0 || Height <= 0) return;
            _arkaPlanCache?.Dispose();
            _arkaPlanCache = new Bitmap(Width, Height);
            using var g = Graphics.FromImage(_arkaPlanCache);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width, Height);

            using (var grad = new LinearGradientBrush(rect, Color.FromArgb(10, 11, 15), Color.FromArgb(20, 17, 13), 38f))
                g.FillRectangle(grad, rect);

            using (var spot1 = new GraphicsPath())
            {
                spot1.AddEllipse(rect.Width - TemaPaleti.S(640), -TemaPaleti.S(260), TemaPaleti.S(920), TemaPaleti.S(640));
                using var b1 = new PathGradientBrush(spot1)
                {
                    CenterColor = Color.FromArgb(30, 232, 194, 104),
                    SurroundColors = new[] { Color.FromArgb(0, 10, 11, 15) }
                };
                g.FillPath(b1, spot1);
            }

            using (var spot2 = new GraphicsPath())
            {
                spot2.AddEllipse(-TemaPaleti.S(220), rect.Height - TemaPaleti.S(340), TemaPaleti.S(640), TemaPaleti.S(520));
                using var b2 = new PathGradientBrush(spot2)
                {
                    CenterColor = Color.FromArgb(16, 198, 152, 60),
                    SurroundColors = new[] { Color.FromArgb(0, 10, 11, 15) }
                };
                g.FillPath(b2, spot2);
            }

            using var kafes = new Pen(Color.FromArgb(9, 228, 192, 106), 1f);
            int step = TemaPaleti.S(84);
            for (int x = -rect.Height; x < rect.Width + rect.Height; x += step)
            {
                g.DrawLine(kafes, x, 0, x + rect.Height, rect.Height);
                g.DrawLine(kafes, x, rect.Height, x + rect.Height, 0);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            if (_arkaPlanCache == null || _arkaPlanCache.Width != Width || _arkaPlanCache.Height != Height)
                OnbellegiOlustur();
            if (_arkaPlanCache != null)
                e.Graphics.DrawImageUnscaled(_arkaPlanCache, 0, 0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _arkaPlanCache?.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Fırçalanmış şampanya-altın çift hatlı, üst cam parıltılı ve köşe elmas detaylı lüks vitrin kartı.
    /// </summary>
    public class LuksKartPanel : Panel
    {
        public Color UstVurguRengi { get; set; } = TemaPaleti.Altin;
        public bool UstVurguGoster { get; set; }
        public int KoseYaricap { get; set; } = 12;

        public LuksKartPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = TemaPaleti.KartZemin;
            Padding = new Padding(TemaPaleti.S(14));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            if (r.Width <= 6 || r.Height <= 6) return;

            int radius = TemaPaleti.S(KoseYaricap);
            using var path = TemaPaleti.YuvarlakDikdortgen(r, radius);

            // Çok katmanlı lüks mat kadife gövde
            using (var bg = new LinearGradientBrush(r, Color.FromArgb(26, 27, 35), Color.FromArgb(15, 16, 22), 115f))
                g.FillPath(bg, path);

            // Üstten yumuşak cam vitrin parıltısı
            g.SetClip(path);
            var sheenRect = new Rectangle(r.X, r.Y, r.Width, Math.Max(12, r.Height / 4));
            using (var sheen = new LinearGradientBrush(sheenRect, Color.FromArgb(18, 255, 232, 168), Color.FromArgb(0, 255, 232, 168), 90f))
                g.FillRectangle(sheen, sheenRect);

            if (UstVurguGoster)
            {
                using var topGrad = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, TemaPaleti.S(3)),
                    Color.FromArgb(80, UstVurguRengi), UstVurguRengi, 0f);
                g.FillRectangle(topGrad, r.X, r.Y, r.Width, TemaPaleti.S(3));
            }
            g.ResetClip();

            // Dış yumuşak altın hale + iç keskin fırçalanmış altın çerçeve
            using (var glowPen = new Pen(Color.FromArgb(30, 228, 192, 106), 2.6f))
                g.DrawPath(glowPen, path);

            using (var borderBrush = new LinearGradientBrush(r, Color.FromArgb(175, 240, 206, 120), Color.FromArgb(52, 136, 104, 42), 35f))
            using (var pen = new Pen(borderBrush, 1.25f))
                g.DrawPath(pen, path);
        }
    }

    /// <summary>
    /// Haute Joaillerie stilinde, altın fotoğraf haleli, cam rozetli ve sıfır taşmalı canlı altın vitrin kartı.
    /// </summary>
    public sealed class AltinVitrinKarti : Control
    {
        private AltinUrunu _urun;
        private bool _secili;
        private bool _hover;
        private decimal _tikFark;

        public event Action<string> KartaTiklandi;
        public string AltinKodu => _urun?.Kod;

        public AltinVitrinKarti()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Margin = new Padding(TemaPaleti.S(5));
        }

        public void Guncelle(AltinUrunu urun, bool secili, decimal tikFark)
        {
            _urun = urun;
            _secili = secili;
            _tikFark = tikFark;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_urun != null) KartaTiklandi?.Invoke(_urun.Kod);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_urun == null || Width < 20 || Height < 20) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            int rad = TemaPaleti.S(12);
            using var path = TemaPaleti.YuvarlakDikdortgen(r, rad);

            Color c1 = _secili ? Color.FromArgb(52, 42, 20)
                     : _tikFark > 0 ? Color.FromArgb(18, 42, 32)
                     : _tikFark < 0 ? Color.FromArgb(48, 20, 24)
                     : _hover ? Color.FromArgb(35, 36, 46)
                     : Color.FromArgb(24, 25, 33);
            Color c2 = _secili ? Color.FromArgb(24, 20, 12) : Color.FromArgb(14, 15, 21);

            using (var bg = new LinearGradientBrush(r, c1, c2, 115f))
                g.FillPath(bg, path);

            // Üst ince altın cam yansıması
            g.SetClip(path);
            using (var topSheen = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, TemaPaleti.S(26)),
                Color.FromArgb(_secili ? 34 : 16, 250, 224, 148), Color.FromArgb(0, 250, 224, 148), 90f))
                g.FillRectangle(topSheen, r.X, r.Y, r.Width, TemaPaleti.S(26));
            g.ResetClip();

            // Dış çerçeve
            if (_secili || _hover)
            {
                using var glow = new Pen(Color.FromArgb(_secili ? 70 : 35, TemaPaleti.AltinParlak), 3.0f);
                g.DrawPath(glow, path);
            }

            Color borderCol = _secili ? TemaPaleti.AltinParlak
                            : _tikFark > 0 ? TemaPaleti.Yesil
                            : _tikFark < 0 ? TemaPaleti.Kirmizi
                            : _hover ? TemaPaleti.Altin
                            : Color.FromArgb(95, 205, 168, 88);

            using (var pen = new Pen(borderCol, _secili ? 1.8f : 1.15f))
                g.DrawPath(pen, path);

            // Sol: Altın hale ışıklı stüdyo fotoğrafı
            int pad = TemaPaleti.S(10);
            int imgSize = Math.Max(TemaPaleti.S(48), Math.Min(Height - pad * 2, TemaPaleti.S(76)));
            int imgY = (Height - imgSize) / 2;

            using (var haloPath = new GraphicsPath())
            {
                haloPath.AddEllipse(pad - TemaPaleti.S(6), imgY - TemaPaleti.S(6), imgSize + TemaPaleti.S(12), imgSize + TemaPaleti.S(12));
                using var hb = new PathGradientBrush(haloPath)
                {
                    CenterColor = Color.FromArgb(_secili ? 65 : 34, 240, 204, 110),
                    SurroundColors = new[] { Color.FromArgb(0, 20, 20, 24) }
                };
                g.FillPath(hb, haloPath);
            }

            var img = AltinGorselDeposu.AltinGorseliGetir(_urun.Kod, imgSize);
            g.DrawImage(img, pad, imgY, imgSize, imgSize);

            // Sağ metin alanı — 3 katmanlı yüksek kontrastlı mücevherat tipografisi
            int tx = pad + imgSize + TemaPaleti.S(11);
            int tw = Math.Max(20, Width - tx - pad);
            int rowH = (Height - pad * 2) / 3;

            var sfSol = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            // Katman 1: Altın Adı + Ayar Cam Rozeti
            int rozetW = TemaPaleti.S(36);
            int rozetH = Math.Min(rowH - 2, TemaPaleti.S(20));
            var rRozet = new Rectangle(tx + tw - rozetW, pad + (rowH - rozetH) / 2, rozetW, rozetH);
            using (var rp = TemaPaleti.YuvarlakDikdortgen(rRozet, TemaPaleti.S(6)))
            {
                using var rb = new SolidBrush(Color.FromArgb(44, 240, 204, 110));
                g.FillPath(rb, rp);
                using var rpen = new Pen(Color.FromArgb(110, 240, 204, 110), 0.9f);
                g.DrawPath(rpen, rp);
            }

            using var fRozet = new Font("Segoe UI Semibold", 7.1f);
            using var bAltin = new SolidBrush(TemaPaleti.AltinParlak);
            g.DrawString($"{_urun.Ayar}K", fRozet, bAltin, rRozet, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });

            using var fAd = new Font("Segoe UI Semibold", 8.8f);
            g.DrawString(_urun.Ad, fAd, bAltin, new Rectangle(tx, pad, Math.Max(10, tw - rozetW - TemaPaleti.S(5)), rowH), sfSol);

            // Katman 2: Büyük, keskin, lüks SATIŞ fiyatı
            using var fSatis = new Font("Georgia", 12.2f, FontStyle.Bold);
            using var bBeyaz = new SolidBrush(Color.White);
            g.DrawString($"{_urun.SatisFiyati:N2} ₺", fSatis, bBeyaz, new Rectangle(tx, pad + rowH, tw, rowH), sfSol);

            // Katman 3: Alış + Cam Değişim Rozeti (Yeşil / Kırmızı)
            int yAlt = pad + rowH * 2;
            bool yukari = _tikFark != 0 ? _tikFark > 0 : _urun.DegisimYuzdesi >= 0;
            Color yonRenk = yukari ? TemaPaleti.Yesil : TemaPaleti.Kirmizi;
            string degStr = _tikFark != 0
                ? $"{(_tikFark > 0 ? "▲ +" : "▼ ")}{_tikFark:N2}"
                : $"{(yukari ? "▲" : "▼")} {Math.Abs(_urun.DegisimYuzdesi):N2}%";

            int degW = TemaPaleti.S(68);
            int degH = Math.Min(rowH - 2, TemaPaleti.S(20));
            var rDeg = new Rectangle(tx + tw - degW, yAlt + (rowH - degH) / 2, degW, degH);
            using (var dp = TemaPaleti.YuvarlakDikdortgen(rDeg, TemaPaleti.S(6)))
            {
                using var db = new SolidBrush(Color.FromArgb(36, yonRenk));
                g.FillPath(db, dp);
                using var dpen = new Pen(Color.FromArgb(115, yonRenk), 0.9f);
                g.DrawPath(dpen, dp);
            }

            using var fAlt = new Font("Segoe UI", 7.9f);
            using var fDeg = new Font("Segoe UI Semibold", 7.4f);
            using var bSoluk = new SolidBrush(TemaPaleti.MetinSoluk);
            using var bYon = new SolidBrush(yonRenk);

            g.DrawString($"Alış {_urun.AlisFiyati:N0} ₺", fAlt, bSoluk, new Rectangle(tx, yAlt, Math.Max(10, tw - degW - TemaPaleti.S(4)), rowH), sfSol);
            g.DrawString(degStr, fDeg, bYon, rDeg, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
        }
    }

    /// <summary>
    /// V5 Haute Joaillerie DPI-uyarlı tasarım sistemi, lüks editör stilleri ve vektör ikon motoru.
    /// </summary>
    public static class TemaPaleti
    {
        public static float Olcek { get; private set; } = 1.0f;

        public static void DpiOlceginiBaslat(Control referans = null)
        {
            try
            {
                if (referans != null && referans.DeviceDpi > 0)
                {
                    Olcek = Math.Max(1.0f, referans.DeviceDpi / 96f);
                    return;
                }
                using var g = Graphics.FromHwnd(IntPtr.Zero);
                Olcek = Math.Max(1.0f, g.DpiX / 96f);
            }
            catch { Olcek = 1.0f; }
        }

        public static int S(int px) => (int)Math.Round(px * Olcek);

        public static readonly Color ArkaPlan = Color.FromArgb(11, 12, 16);
        public static readonly Color KartZemin = Color.FromArgb(20, 21, 28);
        public static readonly Color KartZeminKoyu = Color.FromArgb(13, 14, 20);
        public static readonly Color Kenarlik = Color.FromArgb(88, 72, 42);
        public static readonly Color Altin = Color.FromArgb(228, 192, 106);
        public static readonly Color AltinParlak = Color.FromArgb(250, 224, 144);
        public static readonly Color AltinKoyu = Color.FromArgb(178, 134, 42);
        public static readonly Color Yesil = Color.FromArgb(52, 211, 153);
        public static readonly Color Kirmizi = Color.FromArgb(248, 113, 113);
        public static readonly Color Mavi = Color.FromArgb(96, 165, 250);
        public static readonly Color MetinAna = Color.FromArgb(246, 246, 249);
        public static readonly Color MetinSoluk = Color.FromArgb(158, 162, 178);

        public static GraphicsPath YuvarlakDikdortgen(Rectangle r, int radius)
        {
            int d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// Standart DevExpress editörlerini (TextEdit, SpinEdit, LookUpEdit, ComboBoxEdit) altın kenarlıklı obsidian lüks stile çevirir.
        /// </summary>
        public static void EditorStilUygula(BaseEdit edit)
        {
            if (edit == null) return;
            edit.BorderStyle = BorderStyles.Simple;
            edit.Properties.Appearance.BackColor = Color.FromArgb(14, 15, 22);
            edit.Properties.Appearance.ForeColor = MetinAna;
            edit.Properties.Appearance.BorderColor = Color.FromArgb(98, 80, 44);
            edit.Properties.Appearance.Font = new Font("Segoe UI", 9.4f);
            edit.Properties.Appearance.Options.UseBackColor = true;
            edit.Properties.Appearance.Options.UseForeColor = true;
            edit.Properties.Appearance.Options.UseBorderColor = true;
            edit.Properties.Appearance.Options.UseFont = true;

            edit.Properties.AppearanceFocused.BackColor = Color.FromArgb(20, 22, 32);
            edit.Properties.AppearanceFocused.BorderColor = AltinParlak;
            edit.Properties.AppearanceFocused.Options.UseBackColor = true;
            edit.Properties.AppearanceFocused.Options.UseBorderColor = true;
        }

        public static void TumEditorlereLuksStilUygula(Control kok)
        {
            foreach (Control c in kok.Controls)
            {
                if (c is BaseEdit be && c is not RadioGroup)
                    EditorStilUygula(be);
                if (c.HasChildren)
                    TumEditorlereLuksStilUygula(c);
            }
        }

        public static void VektorIkonCiz(Graphics g, MenuIkonTuru tur, Rectangle r, Color renk)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float stroke = Math.Max(1.5f, 1.6f * Olcek);
            using var pen = new Pen(renk, stroke) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var brush = new SolidBrush(renk);

            float x = r.X, y = r.Y, w = r.Width, h = r.Height;

            switch (tur)
            {
                case MenuIkonTuru.Vitrin:
                    PointF[] elmas =
                    {
                        new PointF(x + w * 0.25f, y + h * 0.14f),
                        new PointF(x + w * 0.75f, y + h * 0.14f),
                        new PointF(x + w * 0.94f, y + h * 0.40f),
                        new PointF(x + w * 0.50f, y + h * 0.90f),
                        new PointF(x + w * 0.06f, y + h * 0.40f)
                    };
                    g.DrawPolygon(pen, elmas);
                    g.DrawLine(pen, x + w * 0.06f, y + h * 0.40f, x + w * 0.94f, y + h * 0.40f);
                    g.DrawLine(pen, x + w * 0.36f, y + h * 0.40f, x + w * 0.50f, y + h * 0.90f);
                    g.DrawLine(pen, x + w * 0.64f, y + h * 0.40f, x + w * 0.50f, y + h * 0.90f);
                    break;

                case MenuIkonTuru.SatisPos:
                    g.DrawRectangle(pen, x + w * 0.18f, y + h * 0.12f, w * 0.64f, h * 0.76f);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.34f, x + w * 0.70f, y + h * 0.34f);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.52f, x + w * 0.70f, y + h * 0.52f);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.70f, x + w * 0.56f, y + h * 0.70f);
                    break;

                case MenuIkonTuru.YapayZeka:
                    PointF[] yildiz =
                    {
                        new PointF(x + w * 0.50f, y + h * 0.08f),
                        new PointF(x + w * 0.62f, y + h * 0.38f),
                        new PointF(x + w * 0.92f, y + h * 0.50f),
                        new PointF(x + w * 0.62f, y + h * 0.62f),
                        new PointF(x + w * 0.50f, y + h * 0.92f),
                        new PointF(x + w * 0.38f, y + h * 0.62f),
                        new PointF(x + w * 0.08f, y + h * 0.50f),
                        new PointF(x + w * 0.38f, y + h * 0.38f)
                    };
                    g.DrawPolygon(pen, yildiz);
                    g.FillEllipse(brush, x + w * 0.44f, y + h * 0.44f, w * 0.12f, h * 0.12f);
                    break;

                case MenuIkonTuru.StokKasa:
                    g.DrawRectangle(pen, x + w * 0.30f, y + h * 0.18f, w * 0.40f, h * 0.28f);
                    g.DrawRectangle(pen, x + w * 0.10f, y + h * 0.54f, w * 0.36f, h * 0.28f);
                    g.DrawRectangle(pen, x + w * 0.54f, y + h * 0.54f, w * 0.36f, h * 0.28f);
                    break;

                case MenuIkonTuru.GecmisMusteri:
                    g.DrawEllipse(pen, x + w * 0.32f, y + h * 0.12f, w * 0.36f, h * 0.36f);
                    g.DrawArc(pen, x + w * 0.14f, y + h * 0.52f, w * 0.72f, h * 0.52f, 180, 180);
                    break;

                case MenuIkonTuru.MusteriEkran:
                    g.DrawRectangle(pen, x + w * 0.10f, y + h * 0.16f, w * 0.80f, h * 0.52f);
                    g.DrawLine(pen, x + w * 0.50f, y + h * 0.68f, x + w * 0.50f, y + h * 0.86f);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.86f, x + w * 0.70f, y + h * 0.86f);
                    break;
            }
        }

        public static void GridStilUygula(GridView view, int satirYuksekligi = 36)
        {
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsView.ColumnAutoWidth = true;
            view.OptionsView.ShowIndicator = false;
            view.OptionsView.RowAutoHeight = false;
            view.RowHeight = S(satirYuksekligi);
            view.ColumnPanelRowHeight = S(38);
            view.OptionsFind.AlwaysVisible = false;

            view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9.0f);
            view.Appearance.HeaderPanel.ForeColor = AltinParlak;
            view.Appearance.HeaderPanel.BackColor = Color.FromArgb(14, 15, 21);
            view.Appearance.HeaderPanel.Options.UseFont = true;
            view.Appearance.HeaderPanel.Options.UseForeColor = true;
            view.Appearance.HeaderPanel.Options.UseBackColor = true;

            view.Appearance.Row.Font = new Font("Segoe UI", 9.2f);
            view.Appearance.Row.ForeColor = MetinAna;
            view.Appearance.Row.BackColor = Color.FromArgb(20, 21, 28);
            view.Appearance.Row.Options.UseFont = true;
            view.Appearance.Row.Options.UseForeColor = true;
            view.Appearance.Row.Options.UseBackColor = true;

            view.Appearance.EvenRow.BackColor = Color.FromArgb(25, 26, 35);
            view.Appearance.EvenRow.Options.UseBackColor = true;

            view.Appearance.FocusedRow.BackColor = Color.FromArgb(62, 48, 20);
            view.Appearance.FocusedRow.ForeColor = Color.White;
            view.Appearance.FocusedRow.Options.UseBackColor = true;
            view.Appearance.FocusedRow.Options.UseForeColor = true;

            view.Appearance.FooterPanel.Font = new Font("Segoe UI Semibold", 9.2f);
            view.Appearance.FooterPanel.ForeColor = AltinParlak;
            view.Appearance.FooterPanel.Options.UseFont = true;
            view.Appearance.FooterPanel.Options.UseForeColor = true;
        }

        public static SimpleButton AltinButonOlustur(string metin, int genislik = 165, int yukseklik = 36)
        {
            var btn = new SimpleButton
            {
                Text = metin,
                Width = S(genislik),
                Height = S(yukseklik),
                Cursor = Cursors.Hand
            };
            btn.Appearance.BackColor = Color.FromArgb(184, 138, 42);
            btn.Appearance.BackColor2 = Color.FromArgb(245, 214, 128);
            btn.Appearance.GradientMode = LinearGradientMode.ForwardDiagonal;
            btn.Appearance.BorderColor = AltinParlak;
            btn.Appearance.ForeColor = Color.FromArgb(14, 13, 10);
            btn.Appearance.Font = new Font("Segoe UI Semibold", 9.1f);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseBorderColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            btn.Appearance.Options.UseTextOptions = true;

            btn.AppearanceHovered.BackColor = Color.FromArgb(212, 166, 62);
            btn.AppearanceHovered.BackColor2 = Color.FromArgb(255, 232, 160);
            btn.AppearanceHovered.GradientMode = LinearGradientMode.ForwardDiagonal;
            btn.AppearanceHovered.ForeColor = Color.Black;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseForeColor = true;
            btn.ButtonStyle = BorderStyles.Simple;
            return btn;
        }

        public static SimpleButton IkincilButonOlustur(string metin, Color? yaziRenk = null, int genislik = 150, int yukseklik = 36)
        {
            var btn = new SimpleButton
            {
                Text = metin,
                Width = S(genislik),
                Height = S(yukseklik),
                Cursor = Cursors.Hand
            };
            btn.Appearance.BackColor = Color.FromArgb(24, 26, 36);
            btn.Appearance.BackColor2 = Color.FromArgb(17, 18, 25);
            btn.Appearance.GradientMode = LinearGradientMode.Vertical;
            btn.Appearance.BorderColor = Color.FromArgb(105, 86, 46);
            btn.Appearance.ForeColor = yaziRenk ?? MetinAna;
            btn.Appearance.Font = new Font("Segoe UI Semibold", 8.8f);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseBorderColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            btn.Appearance.Options.UseTextOptions = true;

            btn.AppearanceHovered.BackColor = Color.FromArgb(44, 38, 22);
            btn.AppearanceHovered.BorderColor = Altin;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseBorderColor = true;
            btn.ButtonStyle = BorderStyles.Simple;
            return btn;
        }

        public static LuksKartPanel KartPanelOlustur(Padding? padding = null, bool ustVurgu = false, Color? vurguRengi = null)
        {
            return new LuksKartPanel
            {
                Padding = padding ?? new Padding(S(12)),
                UstVurguGoster = ustVurgu,
                UstVurguRengi = vurguRengi ?? Altin
            };
        }

        public static LabelControl BaslikEtiketi(string metin, float boyut = 10.2f, Color? renk = null)
        {
            var lbl = new LabelControl
            {
                Text = metin,
                AutoSizeMode = LabelAutoSizeMode.Default
            };
            lbl.Appearance.Font = new Font("Georgia", boyut, FontStyle.Bold);
            lbl.Appearance.ForeColor = renk ?? AltinParlak;
            lbl.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            lbl.Appearance.Options.UseFont = true;
            lbl.Appearance.Options.UseForeColor = true;
            lbl.Appearance.Options.UseTextOptions = true;
            return lbl;
        }
    }
}
