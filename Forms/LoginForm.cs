using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraEditors;

namespace AureliaAI_Kuyumculuk.Forms
{
    /// <summary>
    /// Lüks siyah kadife & şampanya altın KEKLİK KUYUMCULUK — Rol Tabanlı Giriş Ekranı.
    /// </summary>
    public sealed class LoginForm : XtraForm
    {
        private readonly IVeritabaniServisi _db;
        public Kullanici GirisYapanKullanici { get; private set; }

        private TextEdit _txtKullanici;
        private TextEdit _txtSifre;
        private LabelControl _lblHata;

        public LoginForm(IVeritabaniServisi db)
        {
            _db = db;
            TemaPaleti.DpiOlceginiBaslat(this);

            Text = "KEKLİK KUYUMCULUK — Sistem Girişi";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(TemaPaleti.S(820), TemaPaleti.S(480));

            ArayuzOlustur();
        }

        private void ArayuzOlustur()
        {
            var ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = TemaPaleti.ArkaPlan };
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

            // SOL MARKA VİTRİNİ
            var sol = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black, Padding = new Padding(TemaPaleti.S(24)) };
            sol.Paint += (s, e) =>
            {
                using var p = new Pen(TemaPaleti.AltinKoyu, 2f);
                e.Graphics.DrawLine(p, sol.Width - 1, 0, sol.Width - 1, sol.Height);
            };

            var solStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Black };
            solStack.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            solStack.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
            solStack.RowStyles.Add(new RowStyle(SizeType.Percent, 18));

            var pbLogo = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AltinGorselDeposu.LogoGetir(),
                BackColor = Color.Black
            };
            solStack.Controls.Add(pbLogo, 0, 0);

            var lblSlogan = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "YAPAY ZEKA DESTEKLİ\nKUYUMCULUK & HAS MUHASEBE ERP"
            };
            lblSlogan.Appearance.Font = new Font("Segoe UI Semibold", 9.4f);
            lblSlogan.Appearance.ForeColor = TemaPaleti.Altin;
            lblSlogan.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            lblSlogan.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            lblSlogan.Appearance.TextOptions.HotkeyPrefix = DevExpress.Utils.HKeyPrefix.None;
            lblSlogan.Appearance.Options.UseFont = true;
            lblSlogan.Appearance.Options.UseForeColor = true;
            lblSlogan.Appearance.Options.UseTextOptions = true;
            solStack.Controls.Add(lblSlogan, 0, 1);

            var lblAdres = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "İzzetpaşa Camii Pasajı No: 82/A • Elazığ\nTel: 0532 516 44 23 • @keklikkuyumculuk"
            };
            lblAdres.Appearance.Font = new Font("Segoe UI", 8.0f);
            lblAdres.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            lblAdres.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            lblAdres.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            lblAdres.Appearance.Options.UseFont = true;
            lblAdres.Appearance.Options.UseForeColor = true;
            lblAdres.Appearance.Options.UseTextOptions = true;
            solStack.Controls.Add(lblAdres, 0, 2);
            sol.Controls.Add(solStack);
            ana.Controls.Add(sol, 0, 0);

            // SAĞ GİRİŞ FORMU
            var sagBg = new LuksArkaPlanPanel { Dock = DockStyle.Fill, Padding = new Padding(TemaPaleti.S(34), TemaPaleti.S(28), TemaPaleti.S(34), TemaPaleti.S(24)) };
            var f = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 9, BackColor = Color.Transparent };
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(36))); // Başlık
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(28))); // Alt başlık
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(24))); // Kullanıcı lbl
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(40))); // Kullanıcı txt
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(24))); // Şifre lbl
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(40))); // Şifre txt
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(28))); // Hata lbl
            f.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(48))); // Giriş btn
            f.RowStyles.Add(new RowStyle(SizeType.Percent, 100));               // Hızlı rol seçimi

            var lblBaslik = TemaPaleti.BaslikEtiketi("HOŞ GELDİNİZ", 14.5f, TemaPaleti.AltinParlak);
            lblBaslik.Dock = DockStyle.Fill;
            f.Controls.Add(lblBaslik, 0, 0);

            var lblAlt = new LabelControl { Text = "Devam etmek için yetkili hesabınızla oturum açın.", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            lblAlt.Appearance.Font = new Font("Segoe UI", 8.6f);
            lblAlt.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            lblAlt.Appearance.Options.UseFont = true;
            lblAlt.Appearance.Options.UseForeColor = true;
            f.Controls.Add(lblAlt, 0, 1);

            f.Controls.Add(Etiket("Kullanıcı Adı"), 0, 2);
            _txtKullanici = new TextEdit { Dock = DockStyle.Fill, Text = "admin" };
            _txtKullanici.Properties.Appearance.Font = new Font("Segoe UI", 10f);
            f.Controls.Add(_txtKullanici, 0, 3);

            f.Controls.Add(Etiket("Şifre"), 0, 4);
            _txtSifre = new TextEdit { Dock = DockStyle.Fill, Text = "1234" };
            _txtSifre.Properties.UseSystemPasswordChar = true;
            _txtSifre.Properties.Appearance.Font = new Font("Segoe UI", 10f);
            _txtSifre.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) GirisYap(); };
            f.Controls.Add(_txtSifre, 0, 5);

            _lblHata = new LabelControl { Text = "", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _lblHata.Appearance.Font = new Font("Segoe UI Semibold", 8.5f);
            _lblHata.Appearance.ForeColor = TemaPaleti.Kirmizi;
            _lblHata.Appearance.Options.UseFont = true;
            _lblHata.Appearance.Options.UseForeColor = true;
            f.Controls.Add(_lblHata, 0, 6);

            var btnGiris = TemaPaleti.AltinButonOlustur("OTURUM AÇ", 260, 42);
            btnGiris.Dock = DockStyle.Fill;
            btnGiris.Click += (_, _) => GirisYap();
            f.Controls.Add(btnGiris, 0, 7);

            // Hızlı Rol Butonları (Sunumda anlık geçiş için)
            var hizliPanel = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = TemaPaleti.S(58), ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
            hizliPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            hizliPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            hizliPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(20)));
            hizliPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var lblHizli = Etiket("Hızlı Demo Hesapları (Şifre: 1234):");
            hizliPanel.Controls.Add(lblHizli, 0, 0);
            hizliPanel.SetColumnSpan(lblHizli, 2);

            var btnAdmin = TemaPaleti.IkincilButonOlustur("Yönetici (Kaan Mert)", TemaPaleti.Altin, 150, 32);
            btnAdmin.Dock = DockStyle.Fill;
            btnAdmin.Margin = new Padding(0, 2, TemaPaleti.S(6), 0);
            btnAdmin.Click += (_, _) => { _txtKullanici.Text = "admin"; _txtSifre.Text = "1234"; GirisYap(); };
            hizliPanel.Controls.Add(btnAdmin, 0, 1);

            var btnZihni = TemaPaleti.IkincilButonOlustur("Mağaza Sahibi (Zihni)", TemaPaleti.MetinAna, 150, 32);
            btnZihni.Dock = DockStyle.Fill;
            btnZihni.Margin = new Padding(TemaPaleti.S(6), 2, 0, 0);
            btnZihni.Click += (_, _) => { _txtKullanici.Text = "zihni"; _txtSifre.Text = "1234"; GirisYap(); };
            hizliPanel.Controls.Add(btnZihni, 1, 1);

            f.Controls.Add(hizliPanel, 0, 8);
            sagBg.Controls.Add(f);
            ana.Controls.Add(sagBg, 1, 0);
            Controls.Add(ana);
            TemaPaleti.TumEditorlereLuksStilUygula(this);
        }

        private void GirisYap()
        {
            var kullanici = _db.GirisDogrula(_txtKullanici.Text, _txtSifre.Text);
            if (kullanici == null)
            {
                _lblHata.Text = "Hatalı kullanıcı adı veya şifre! (Varsayılan: admin / 1234)";
                return;
            }
            GirisYapanKullanici = kullanici;
            DialogResult = DialogResult.OK;
            Close();
        }

        private static LabelControl Etiket(string metin)
        {
            var l = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            l.Appearance.Font = new Font("Segoe UI Semibold", 8.4f);
            l.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            l.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Bottom;
            l.Appearance.Options.UseFont = true;
            l.Appearance.Options.UseForeColor = true;
            l.Appearance.Options.UseTextOptions = true;
            return l;
        }
    }
}
