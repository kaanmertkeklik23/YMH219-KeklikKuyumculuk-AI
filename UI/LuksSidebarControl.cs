using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AureliaAI_Kuyumculuk.UI
{
    /// <summary>
    /// Lüks kuyumculuk showroom sol navigasyon menüsü:
    /// Gerçek Keklik Kuyumculuk logosu, kategori başlıkları, keskin vektör ikonlar, aktif altın parlama pili,
    /// canlı stok/durum rozetleri ve alt kasa/müşteri ekranı kartı.
    /// </summary>
    public sealed class LuksSidebarControl : Control
    {
        private sealed class NavOge
        {
            public string Kategori { get; set; }
            public string Baslik { get; set; }
            public string AltBaslik { get; set; }
            public MenuIkonTuru Ikon { get; set; }
            public int SayfaIndeks { get; set; }
            public string RozetMetin { get; set; }
            public Color RozetRenk { get; set; }
            public Rectangle Alan { get; set; }
        }

        private readonly List<NavOge> _ogeler = new List<NavOge>();
        private Rectangle _musteriEkranBtnAlan;
        private Rectangle _ceviriciBtnAlan;
        private Rectangle _alarmBtnAlan;
        private Rectangle _instagramAlan;
        private int _seciliIndeks;
        private int _hoverIndeks = -1;
        private bool _hoverMusteriBtn;
        private bool _hoverCeviriciBtn;
        private bool _hoverAlarmBtn;
        private bool _hoverInstagram;
        private int _kritikStokSayisi;
        private int _aktifAlarmSayisi;
        private string _kullaniciAd = "Kaan Mert KEKLİK";
        private string _kullaniciRol = "Yönetici";

        public void KullaniciBilgisiniAyarla(string adSoyad, string rol)
        {
            if (!string.IsNullOrWhiteSpace(adSoyad)) _kullaniciAd = adSoyad;
            if (!string.IsNullOrWhiteSpace(rol)) _kullaniciRol = rol;
            Invalidate();
        }

        public void AktifAlarmSayisiniGuncelle(int sayi)
        {
            _aktifAlarmSayisi = Math.Max(0, sayi);
            Invalidate();
        }

        public event Action<int> SayfaSecildi;
        public event Action MusteriEkraniIstendi;
        public event Action AltinCeviriciIstendi;
        public event Action KurAlarmlariIstendi;

        public LuksSidebarControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Left;
            Width = TemaPaleti.S(258);
            Cursor = Cursors.Hand;

            _ogeler.Add(new NavOge
            {
                Kategori = "GÖSTERGE PANELİ",
                Baslik = "Canlı Vitrin",
                AltBaslik = "Anlık kurlar & grafikler",
                Ikon = MenuIkonTuru.Vitrin,
                SayfaIndeks = 0,
                RozetMetin = "CANLI",
                RozetRenk = TemaPaleti.Yesil
            });
            _ogeler.Add(new NavOge
            {
                Kategori = "TEZGÂH & OPERASYON",
                Baslik = "Satış & Bozdurma",
                AltBaslik = "POS, AI sepet & QR fiş",
                Ikon = MenuIkonTuru.SatisPos,
                SayfaIndeks = 1
            });
            _ogeler.Add(new NavOge
            {
                Kategori = "YAPAY ZEKA",
                Baslik = "AI Danışmanı",
                AltBaslik = "Trend, bütçe & kâr analizi",
                Ikon = MenuIkonTuru.YapayZeka,
                SayfaIndeks = 2,
                RozetMetin = "6 AI",
                RozetRenk = TemaPaleti.Altin
            });
            _ogeler.Add(new NavOge
            {
                Kategori = "KASA & KAYITLAR",
                Baslik = "Stok & Kurlar",
                AltBaslik = "Has kasa & kritik eşikler",
                Ikon = MenuIkonTuru.StokKasa,
                SayfaIndeks = 3,
                RozetRenk = TemaPaleti.Kirmizi
            });
            _ogeler.Add(new NavOge
            {
                Baslik = "Geçmiş & Müşteri",
                AltBaslik = "Fiş arşivi & cari kayıt",
                Ikon = MenuIkonTuru.GecmisMusteri,
                SayfaIndeks = 4
            });
        }

        public void SeciliSayfayiAyarla(int index)
        {
            _seciliIndeks = index;
            Invalidate();
        }

        public void KritikStokRozetiniGuncelle(int kritikSayi)
        {
            _kritikStokSayisi = kritikSayi;
            var stokOge = _ogeler.Find(o => o.SayfaIndeks == 3);
            if (stokOge != null)
            {
                stokOge.RozetMetin = kritikSayi > 0 ? kritikSayi.ToString() : null;
            }
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int yeniHover = -1;
            for (int i = 0; i < _ogeler.Count; i++)
            {
                if (_ogeler[i].Alan.Contains(e.Location)) { yeniHover = i; break; }
            }
            bool yeniBtn = _musteriEkranBtnAlan.Contains(e.Location);
            bool yeniCev = _ceviriciBtnAlan.Contains(e.Location);
            bool yeniAl = _alarmBtnAlan.Contains(e.Location);
            bool yeniIg = _instagramAlan.Contains(e.Location);
            if (yeniHover != _hoverIndeks || yeniBtn != _hoverMusteriBtn || yeniCev != _hoverCeviriciBtn || yeniAl != _hoverAlarmBtn || yeniIg != _hoverInstagram)
            {
                _hoverIndeks = yeniHover;
                _hoverMusteriBtn = yeniBtn;
                _hoverCeviriciBtn = yeniCev;
                _hoverAlarmBtn = yeniAl;
                _hoverInstagram = yeniIg;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndeks = -1;
            _hoverMusteriBtn = false;
            _hoverCeviriciBtn = false;
            _hoverAlarmBtn = false;
            _hoverInstagram = false;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_instagramAlan.Contains(e.Location))
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "https://www.instagram.com/keklikkuyumculuk/",
                        UseShellExecute = true
                    });
                }
                catch { }
                return;
            }
            if (_ceviriciBtnAlan.Contains(e.Location))
            {
                AltinCeviriciIstendi?.Invoke();
                return;
            }
            if (_alarmBtnAlan.Contains(e.Location))
            {
                KurAlarmlariIstendi?.Invoke();
                return;
            }
            if (_musteriEkranBtnAlan.Contains(e.Location))
            {
                MusteriEkraniIstendi?.Invoke();
                return;
            }
            foreach (var oge in _ogeler)
            {
                if (oge.Alan.Contains(e.Location))
                {
                    _seciliIndeks = oge.SayfaIndeks;
                    Invalidate();
                    SayfaSecildi?.Invoke(oge.SayfaIndeks);
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // Arka plan: derin siyah-antrasit dikey geçiş
            using (var bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(10, 11, 15), Color.FromArgb(17, 16, 15), 90f))
                g.FillRectangle(bg, ClientRectangle);

            // Sağ tarafta ince metalik altın ayırıcı çizgi
            using (var sep = new LinearGradientBrush(new Rectangle(Width - 2, 0, 2, Height), Color.FromArgb(150, 228, 192, 106), Color.FromArgb(30, 120, 96, 40), 90f))
                g.FillRectangle(sep, Width - 1, 0, 1, Height);

            int pad = TemaPaleti.S(14);
            int y = TemaPaleti.S(12);

            // 1) Üst KEKLİK KUYUMCULUK Marka Plaketi
            int logoKartH = TemaPaleti.S(152);
            var logoRect = new Rectangle(pad, y, Width - pad * 2, logoKartH);
            using (var lPath = TemaPaleti.YuvarlakDikdortgen(logoRect, TemaPaleti.S(12)))
            {
                using (var lb = new SolidBrush(Color.Black))
                    g.FillPath(lb, lPath);
                using (var lp = new Pen(Color.FromArgb(135, 228, 192, 106), 1.2f))
                    g.DrawPath(lp, lPath);

                var logo = AltinGorselDeposu.LogoGetir();
                int imgH = logoKartH - TemaPaleti.S(34);
                int imgW = (int)(imgH * ((float)logo.Width / Math.Max(1, logo.Height)));
                if (imgW > logoRect.Width - TemaPaleti.S(16))
                {
                    imgW = logoRect.Width - TemaPaleti.S(16);
                    imgH = (int)(imgW * ((float)logo.Height / Math.Max(1, logo.Width)));
                }
                g.DrawImage(logo, logoRect.X + (logoRect.Width - imgW) / 2, logoRect.Y + TemaPaleti.S(6), imgW, imgH);

                using var fSube = new Font("Segoe UI Semibold", 7.1f);
                using var bAltin = new SolidBrush(_hoverInstagram ? TemaPaleti.AltinParlak : TemaPaleti.Altin);
                _instagramAlan = new Rectangle(logoRect.X, logoRect.Bottom - TemaPaleti.S(25), logoRect.Width, TemaPaleti.S(22));
                g.DrawString("@keklikkuyumculuk • İzzetpaşa / Elazığ", fSube, bAltin, _instagramAlan,
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }

            y += logoKartH + TemaPaleti.S(14);

            // 2) Kategorili Vektör İkonlu Navigasyon Öğeleri
            int ogeH = TemaPaleti.S(54);
            using var fKat = new Font("Segoe UI Semibold", 7.2f);
            using var fBaslik = new Font("Segoe UI Semibold", 9.6f);
            using var fAlt = new Font("Segoe UI", 7.6f);
            using var fRozet = new Font("Segoe UI Semibold", 7.0f);

            for (int i = 0; i < _ogeler.Count; i++)
            {
                var oge = _ogeler[i];
                if (!string.IsNullOrEmpty(oge.Kategori))
                {
                    if (i > 0) y += TemaPaleti.S(8);
                    using var bKat = new SolidBrush(Color.FromArgb(128, 134, 150));
                    g.DrawString(oge.Kategori, fKat, bKat, pad + TemaPaleti.S(4), y);
                    y += TemaPaleti.S(20);
                }

                var itemRect = new Rectangle(pad, y, Width - pad * 2, ogeH);
                oge.Alan = itemRect;

                bool secili = oge.SayfaIndeks == _seciliIndeks;
                bool hover = i == _hoverIndeks;

                if (secili || hover)
                {
                    using var ipath = TemaPaleti.YuvarlakDikdortgen(itemRect, TemaPaleti.S(10));
                    Color cSol = secili ? Color.FromArgb(52, 42, 20) : Color.FromArgb(28, 31, 40);
                    Color cSag = secili ? Color.FromArgb(30, 26, 18) : Color.FromArgb(22, 24, 32);
                    using (var ib = new LinearGradientBrush(itemRect, cSol, cSag, 0f))
                        g.FillPath(ib, ipath);

                    if (secili)
                    {
                        using var ip = new Pen(Color.FromArgb(150, 228, 192, 106), 1.1f);
                        g.DrawPath(ip, ipath);
                        // Parlak sol altın indikatör çubuğu
                        var barRect = new Rectangle(itemRect.X + 1, itemRect.Y + TemaPaleti.S(10), TemaPaleti.S(4), itemRect.Height - TemaPaleti.S(20));
                        using var barPath = TemaPaleti.YuvarlakDikdortgen(barRect, 2);
                        using var barBrush = new SolidBrush(TemaPaleti.AltinParlak);
                        g.FillPath(barBrush, barPath);
                    }
                }

                // Keskin Vektör İkon
                int ikSize = TemaPaleti.S(20);
                var ikRect = new Rectangle(itemRect.X + TemaPaleti.S(14), itemRect.Y + (itemRect.Height - ikSize) / 2, ikSize, ikSize);
                TemaPaleti.VektorIkonCiz(g, oge.Ikon, ikRect, secili ? TemaPaleti.AltinParlak : TemaPaleti.MetinSoluk);

                // Başlık + Alt Açıklama
                int txtX = ikRect.Right + TemaPaleti.S(12);
                int rozetReserve = string.IsNullOrEmpty(oge.RozetMetin) ? TemaPaleti.S(8) : TemaPaleti.S(52);
                int txtW = Math.Max(20, itemRect.Right - txtX - rozetReserve);

                var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                using var bBaslik = new SolidBrush(secili ? Color.White : TemaPaleti.MetinAna);
                using var bAlt = new SolidBrush(secili ? TemaPaleti.Altin : TemaPaleti.MetinSoluk);

                g.DrawString(oge.Baslik, fBaslik, bBaslik, new Rectangle(txtX, itemRect.Y + TemaPaleti.S(6), txtW, TemaPaleti.S(22)), sf);
                g.DrawString(oge.AltBaslik, fAlt, bAlt, new Rectangle(txtX, itemRect.Y + TemaPaleti.S(28), txtW, TemaPaleti.S(18)), sf);

                // Canlı Rozet (CANLI / 6 AI / Kritik Stok Sayısı)
                if (!string.IsNullOrEmpty(oge.RozetMetin))
                {
                    int rw = oge.RozetMetin.Length <= 2 ? TemaPaleti.S(24) : TemaPaleti.S(44);
                    int rh = TemaPaleti.S(19);
                    var rr = new Rectangle(itemRect.Right - rw - TemaPaleti.S(10), itemRect.Y + (itemRect.Height - rh) / 2, rw, rh);
                    using var rpath = TemaPaleti.YuvarlakDikdortgen(rr, TemaPaleti.S(6));
                    using var rbg = new SolidBrush(Color.FromArgb(46, oge.RozetRenk));
                    g.FillPath(rbg, rpath);
                    using var rpen = new Pen(Color.FromArgb(140, oge.RozetRenk), 1f);
                    g.DrawPath(rpen, rpath);
                    using var rtxt = new SolidBrush(oge.RozetRenk);
                    g.DrawString(oge.RozetMetin, fRozet, rtxt, rr, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                }

                y += ogeH + TemaPaleti.S(4);
            }

            // 3) Alt Hızlı Araçlar (Altın Çevirici + Kur Alarmları + Müşteri Ekranı) + Kasiyer Profil Kartı
            int altKartH = TemaPaleti.S(154);
            var altAlan = new Rectangle(pad, Height - altKartH - TemaPaleti.S(12), Width - pad * 2, altKartH);

            int mBtnH = TemaPaleti.S(36);
            int gap = TemaPaleti.S(6);
            int yariW = (altAlan.Width - gap) / 2;

            _ceviriciBtnAlan = new Rectangle(altAlan.X, altAlan.Y, yariW, mBtnH);
            using (var cPath = TemaPaleti.YuvarlakDikdortgen(_ceviriciBtnAlan, TemaPaleti.S(8)))
            {
                using var cb = new SolidBrush(_hoverCeviriciBtn ? Color.FromArgb(56, 46, 22) : Color.FromArgb(24, 26, 36));
                g.FillPath(cb, cPath);
                using var cp = new Pen(TemaPaleti.AltinKoyu, 1.1f);
                g.DrawPath(cp, cPath);
                using var bm = new SolidBrush(TemaPaleti.AltinParlak);
                g.DrawString("Çevirici", new Font("Segoe UI Semibold", 8.3f), bm, _ceviriciBtnAlan,
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }

            _alarmBtnAlan = new Rectangle(_ceviriciBtnAlan.Right + gap, altAlan.Y, altAlan.Width - yariW - gap, mBtnH);
            using (var aPath = TemaPaleti.YuvarlakDikdortgen(_alarmBtnAlan, TemaPaleti.S(8)))
            {
                using var ab = new SolidBrush(_hoverAlarmBtn ? Color.FromArgb(56, 46, 22) : Color.FromArgb(24, 26, 36));
                g.FillPath(ab, aPath);
                using var ap = new Pen(_aktifAlarmSayisi > 0 ? TemaPaleti.Yesil : TemaPaleti.AltinKoyu, 1.1f);
                g.DrawPath(ap, aPath);
                using var ba = new SolidBrush(_aktifAlarmSayisi > 0 ? TemaPaleti.Yesil : TemaPaleti.Altin);
                string alMetin = _aktifAlarmSayisi > 0 ? $"Alarmlar ({_aktifAlarmSayisi})" : "Kur Alarmı";
                g.DrawString(alMetin, new Font("Segoe UI Semibold", 8.1f), ba, _alarmBtnAlan,
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }

            _musteriEkranBtnAlan = new Rectangle(altAlan.X, _ceviriciBtnAlan.Bottom + TemaPaleti.S(6), altAlan.Width, mBtnH);
            using (var mPath = TemaPaleti.YuvarlakDikdortgen(_musteriEkranBtnAlan, TemaPaleti.S(8)))
            {
                using var mb = new SolidBrush(_hoverMusteriBtn ? Color.FromArgb(56, 46, 22) : Color.FromArgb(24, 26, 36));
                g.FillPath(mb, mPath);
                using var mp = new Pen(TemaPaleti.AltinKoyu, 1.1f);
                g.DrawPath(mp, mPath);

                int mik = TemaPaleti.S(15);
                TemaPaleti.VektorIkonCiz(g, MenuIkonTuru.MusteriEkran,
                    new Rectangle(_musteriEkranBtnAlan.X + TemaPaleti.S(12), _musteriEkranBtnAlan.Y + (mBtnH - mik) / 2, mik, mik),
                    TemaPaleti.Altin);

                using var bm = new SolidBrush(TemaPaleti.Altin);
                g.DrawString("Müşteri Kur Ekranı", new Font("Segoe UI Semibold", 8.6f), bm,
                    new Rectangle(_musteriEkranBtnAlan.X + TemaPaleti.S(36), _musteriEkranBtnAlan.Y, _musteriEkranBtnAlan.Width - TemaPaleti.S(42), mBtnH),
                    new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center });
            }

            // Kasiyer Profil Kartı
            var profRect = new Rectangle(altAlan.X, _musteriEkranBtnAlan.Bottom + TemaPaleti.S(8), altAlan.Width, altAlan.Bottom - (_musteriEkranBtnAlan.Bottom + TemaPaleti.S(8)));
            using (var pPath = TemaPaleti.YuvarlakDikdortgen(profRect, TemaPaleti.S(10)))
            {
                using var pb = new SolidBrush(Color.FromArgb(20, 22, 30));
                g.FillPath(pb, pPath);
                using var pp = new Pen(Color.FromArgb(55, 228, 192, 106), 1f);
                g.DrawPath(pp, pPath);

                int av = TemaPaleti.S(34);
                var avRect = new Rectangle(profRect.X + TemaPaleti.S(10), profRect.Y + (profRect.Height - av) / 2, av, av);
                using (var avBrush = new LinearGradientBrush(avRect, TemaPaleti.AltinParlak, TemaPaleti.AltinKoyu, 45f))
                    g.FillEllipse(avBrush, avRect);
                g.DrawString("KK", new Font("Segoe UI", 9.5f, FontStyle.Bold), Brushes.Black, avRect,
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });

                int px = avRect.Right + TemaPaleti.S(10);
                int pw = profRect.Right - px - TemaPaleti.S(8);
                g.DrawString(_kullaniciAd, new Font("Segoe UI Semibold", 8.6f), Brushes.White,
                    new Rectangle(px, profRect.Y + TemaPaleti.S(10), pw, TemaPaleti.S(20)),
                    new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
                using var bYesil = new SolidBrush(TemaPaleti.Yesil);
                g.DrawString($"● {_kullaniciRol} • Canlı Kur", new Font("Segoe UI", 7.4f), bYesil,
                    new Rectangle(px, profRect.Y + TemaPaleti.S(32), pw, TemaPaleti.S(18)),
                    new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
            }
        }
    }
}
