using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Services;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AureliaAI_Kuyumculuk.Controls
{
    /// <summary>
    /// DPI-Uyarlı Çoklu Yapay Zeka (6 Sağlayıcı) Kuyumcu Danışmanı Ekranı.
    /// </summary>
    public sealed class YapayZekaControl : XtraUserControl
    {
        private readonly IVeritabaniServisi _db;
        private readonly IYapayZekaServisi _ai;

        private LabelControl _lblGramTrend, _lblCeyrekTrend, _lblBilezikTrend;
        private RichTextBox _rtbSohbet;
        private TextEdit _txtSoru;
        private SimpleButton _btnGonder;

        private ComboBoxEdit _cmbSaglayici;
        private TextEdit _txtModel;
        private TextEdit _txtApiKey;
        private TextEdit _txtEndpoint;

        public YapayZekaControl(IVeritabaniServisi db, IYapayZekaServisi ai)
        {
            _db = db;
            _ai = ai;
            Dock = DockStyle.Fill;
            BackColor = TemaPaleti.ArkaPlan;

            ArayuzOlustur();
            AyarlariYukle();
            VerileriYenile();
            KarsilamaMesajiYaz();
        }

        private void ArayuzOlustur()
        {
            var arkaPlan = new LuksArkaPlanPanel { Dock = DockStyle.Fill };

            var ana = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(TemaPaleti.S(16), TemaPaleti.S(10), TemaPaleti.S(16), TemaPaleti.S(14)),
                BackColor = Color.Transparent
            };
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));

            var solPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, TemaPaleti.S(12), 0), BackColor = Color.Transparent };
            solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
            solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
            solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 34));

            // 1) Fotoğraflı Trend Kartları
            var trendKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12)), ustVurgu: true, vurguRengi: TemaPaleti.Altin);
            trendKart.Dock = DockStyle.Fill;
            trendKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var trendStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            trendStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(26)));
            trendStack.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));
            trendStack.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));
            trendStack.RowStyles.Add(new RowStyle(SizeType.Percent, 33.4f));

            trendStack.Controls.Add(TemaPaleti.BaslikEtiketi("CANLI AI TREND & ÖNGÖRÜLER", 9.2f), 0, 0);
            trendStack.Controls.Add(FotoluTrendSatiri("GRAM", out _lblGramTrend), 0, 1);
            trendStack.Controls.Add(FotoluTrendSatiri("CEYREK", out _lblCeyrekTrend), 0, 2);
            trendStack.Controls.Add(FotoluTrendSatiri("BILEZIK22", out _lblBilezikTrend), 0, 3);
            trendKart.Controls.Add(trendStack);
            solPanel.Controls.Add(trendKart, 0, 0);

            // 2) Hızlı Analiz Butonları
            var hizliKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12)));
            hizliKart.Dock = DockStyle.Fill;
            hizliKart.Margin = new Padding(0, 0, 0, TemaPaleti.S(8));

            var hizliStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = Color.Transparent };
            hizliStack.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(24)));
            for (int i = 0; i < 5; i++) hizliStack.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

            hizliStack.Controls.Add(TemaPaleti.BaslikEtiketi("TEK TIK AI DANIŞMAN ANALİZLERİ", 9.2f), 0, 0);

            var hizliSorular = new (string Baslik, string Soru)[]
            {
                ("100.000 ₺ Bütçe Yatırım Sepeti Öner", "100.000 TL bütçesi olan müşteriye işçilik kaybı en az olacak şekilde hangi altınları önereyim?"),
                ("15 gr 22K Bilezik → Çeyrek Takas Hesabı", "15 gram 22 ayar bilezik bozdurup yerine çeyrek altın almak isteyen müşteriye kaç adet ve ne kadar fark düşer?"),
                ("Bugünkü Ciro, Kâr & Kasa Analizi", "Bugünkü satış cirosu, kâr ve en çok satan altın analizini çıkar."),
                ("Kritik Stok & Tedarik Sermayesi", "Kritik stok seviyesindeki altınlar hangileri ve tedarik için ne kadar sermaye lazım?"),
                ("Kısa Vadeli Altın Trend Tahmini", "Gram, çeyrek ve 22 ayar altın için kısa vadeli teknik trend tahmini yap.")
            };

            for (int i = 0; i < hizliSorular.Length; i++)
            {
                string soruMetni = hizliSorular[i].Soru;
                var btn = TemaPaleti.IkincilButonOlustur(hizliSorular[i].Baslik, TemaPaleti.MetinAna, 280, 30);
                btn.Dock = DockStyle.Fill;
                btn.Margin = new Padding(0, TemaPaleti.S(2), 0, TemaPaleti.S(2));
                btn.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
                btn.Appearance.Options.UseTextOptions = true;
                btn.Click += async (_, _) => await SoruGonderAsync(soruMetni);
                hizliStack.Controls.Add(btn, 0, i + 1);
            }
            hizliKart.Controls.Add(hizliStack);
            solPanel.Controls.Add(hizliKart, 0, 1);

            // 3) 6 Sağlayıcılı AI Motor Ayarları
            var ayarKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(12)));
            ayarKart.Dock = DockStyle.Fill;

            var ayarGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, BackColor = Color.Transparent };
            ayarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(82)));
            ayarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ayarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(24)));
            for (int r = 1; r <= 4; r++) ayarGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 18));
            ayarGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 28));

            var ayarBaslik = TemaPaleti.BaslikEtiketi("ÇOKLU YAPAY ZEKA SAĞLAYICI AYARLARI", 9.0f);
            ayarGrid.Controls.Add(ayarBaslik, 0, 0);
            ayarGrid.SetColumnSpan(ayarBaslik, 2);

            ayarGrid.Controls.Add(Etiket("AI Motoru:"), 0, 1);
            _cmbSaglayici = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbSaglayici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbSaglayici.Properties.Items.AddRange(new object[]
            {
                "Keklik Yerleşik AI (Çevrimdışı)",
                "Google Gemini API (gemini-2.5-flash)",
                "OpenAI GPT API (gpt-4o-mini)",
                "Groq Cloud (llama-3.3-70b)",
                "DeepSeek API (deepseek-chat)",
                "Yerel Ollama (localhost:11434)"
            });
            _cmbSaglayici.SelectedIndexChanged += (_, _) =>
            {
                _txtModel.Text = _cmbSaglayici.SelectedIndex switch
                {
                    1 => "gemini-2.5-flash",
                    2 => "gpt-4o-mini",
                    3 => "llama-3.3-70b-versatile",
                    4 => "deepseek-chat",
                    5 => "llama3.2",
                    _ => "keklik-local-v2"
                };
            };
            ayarGrid.Controls.Add(_cmbSaglayici, 1, 1);

            ayarGrid.Controls.Add(Etiket("Model:"), 0, 2);
            _txtModel = new TextEdit { Dock = DockStyle.Fill };
            ayarGrid.Controls.Add(_txtModel, 1, 2);

            ayarGrid.Controls.Add(Etiket("API Key:"), 0, 3);
            _txtApiKey = new TextEdit { Dock = DockStyle.Fill };
            _txtApiKey.Properties.UseSystemPasswordChar = true;
            _txtApiKey.Properties.NullValuePrompt = "Bulut AI için anahtar girin (opsiyonel)";
            ayarGrid.Controls.Add(_txtApiKey, 1, 3);

            ayarGrid.Controls.Add(Etiket("Endpoint:"), 0, 4);
            _txtEndpoint = new TextEdit { Dock = DockStyle.Fill };
            _txtEndpoint.Properties.NullValuePrompt = "Boş bırakılırsa otomatik kullanılır";
            ayarGrid.Controls.Add(_txtEndpoint, 1, 4);

            var btnAyarKaydet = TemaPaleti.AltinButonOlustur("AI Motorunu Kaydet", 160, 32);
            btnAyarKaydet.Dock = DockStyle.Fill;
            btnAyarKaydet.Margin = new Padding(0, TemaPaleti.S(4), 0, 0);
            btnAyarKaydet.Click += (_, _) => AyarlariKaydet();
            ayarGrid.Controls.Add(btnAyarKaydet, 1, 5);

            ayarKart.Controls.Add(ayarGrid);
            solPanel.Controls.Add(ayarKart, 0, 2);
            ana.Controls.Add(solPanel, 0, 0);

            // SAĞ KOLON: AI Sohbet Penceresi
            var sagKart = TemaPaleti.KartPanelOlustur(new Padding(TemaPaleti.S(14)), ustVurgu: true, vurguRengi: TemaPaleti.Altin);
            sagKart.Dock = DockStyle.Fill;

            var sohbetLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
            sohbetLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(32)));
            sohbetLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sohbetLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, TemaPaleti.S(46)));

            sohbetLayout.Controls.Add(TemaPaleti.BaslikEtiketi("KEKLİK KUYUMCULUK — ÇOKLU AI FİNANS & SATIŞ DANIŞMANI", 10.0f), 0, 0);

            _rtbSohbet = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(14, 15, 21),
                ForeColor = TemaPaleti.MetinAna,
                Font = new Font("Segoe UI", 9.6f),
                Margin = new Padding(0, TemaPaleti.S(6), 0, TemaPaleti.S(8))
            };
            sohbetLayout.Controls.Add(_rtbSohbet, 0, 1);

            var girisBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            girisBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            girisBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TemaPaleti.S(126)));

            _txtSoru = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, TemaPaleti.S(4), TemaPaleti.S(8), TemaPaleti.S(4)) };
            _txtSoru.Properties.NullValuePrompt = "Örn: 120.000 TL bütçe ile en az işçilik kayıplı altın sepeti öner...";
            _txtSoru.Properties.Appearance.Font = new Font("Segoe UI", 9.5f);
            _txtSoru.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await SoruGonderAsync(_txtSoru.Text);
                }
            };
            girisBar.Controls.Add(_txtSoru, 0, 0);

            _btnGonder = TemaPaleti.AltinButonOlustur("Gönder", 118, 36);
            _btnGonder.Dock = DockStyle.Fill;
            _btnGonder.Click += async (_, _) => await SoruGonderAsync(_txtSoru.Text);
            girisBar.Controls.Add(_btnGonder, 1, 0);

            sohbetLayout.Controls.Add(girisBar, 0, 2);
            sagKart.Controls.Add(sohbetLayout);
            ana.Controls.Add(sagKart, 1, 0);

            arkaPlan.Controls.Add(ana);
            Controls.Add(arkaPlan);
        }

        private static Panel FotoluTrendSatiri(string kod, out LabelControl lbl)
        {
            var pnl = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(16, 17, 23), Margin = new Padding(0, TemaPaleti.S(3), 0, TemaPaleti.S(3)), Padding = new Padding(TemaPaleti.S(6), TemaPaleti.S(4), TemaPaleti.S(6), TemaPaleti.S(4)) };
            var pb = new PictureBox { Dock = DockStyle.Left, Width = TemaPaleti.S(44), SizeMode = PictureBoxSizeMode.Zoom, Image = AltinGorselDeposu.AltinGorseliGetir(kod, TemaPaleti.S(42)) };
            lbl = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Padding = new Padding(TemaPaleti.S(8), 0, 0, 0) };
            lbl.Appearance.ForeColor = TemaPaleti.MetinAna;
            lbl.Appearance.Font = new Font("Segoe UI", 8.2f);
            lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            lbl.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            lbl.Appearance.Options.UseForeColor = true;
            lbl.Appearance.Options.UseFont = true;
            lbl.Appearance.Options.UseTextOptions = true;
            pnl.Controls.Add(lbl);
            pnl.Controls.Add(pb);
            lbl.BringToFront();
            return pnl;
        }

        private static LabelControl Etiket(string metin)
        {
            var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
            l.Appearance.ForeColor = TemaPaleti.MetinSoluk;
            l.Appearance.Font = new Font("Segoe UI Semibold", 8.2f);
            l.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            l.Appearance.Options.UseForeColor = true;
            l.Appearance.Options.UseFont = true;
            l.Appearance.Options.UseTextOptions = true;
            return l;
        }

        public void VerileriYenile()
        {
            TrendYaz(_lblGramTrend, _ai.TrendAnaliziYap("GRAM"));
            TrendYaz(_lblCeyrekTrend, _ai.TrendAnaliziYap("CEYREK"));
            TrendYaz(_lblBilezikTrend, _ai.TrendAnaliziYap("BILEZIK22"));
        }

        private static void TrendYaz(LabelControl lbl, TrendAnalizSonucu t)
        {
            string ok = t.SonPeriyotDegisimYuzde >= 0 ? "▲" : "▼";
            lbl.Text = $"{t.AltinAdi} ({ok}%{Math.Abs(t.SonPeriyotDegisimYuzde):N2}) — {t.Sinyal}\nGüncel: {t.GuncelFiyat:N2} ₺ | Öngörü: {t.TahminiSonrakiFiyat:N2} ₺";
        }

        private void AyarlariYukle()
        {
            var ayar = _db.AyarlariGetir();
            _cmbSaglayici.SelectedIndex = ayar.Saglayici switch
            {
                AiSaglayiciTuru.GeminiBulut => 1,
                AiSaglayiciTuru.OpenAiBulut => 2,
                AiSaglayiciTuru.GroqBulut => 3,
                AiSaglayiciTuru.DeepSeekBulut => 4,
                AiSaglayiciTuru.OllamaYerel => 5,
                _ => 0
            };
            _txtModel.Text = ayar.ModelAdi;
            _txtApiKey.Text = ayar.ApiAnahtari;
            _txtEndpoint.Text = ayar.EndpointUrl;
        }

        private void AyarlariKaydet()
        {
            var ayar = _db.AyarlariGetir();
            ayar.Saglayici = _cmbSaglayici.SelectedIndex switch
            {
                1 => AiSaglayiciTuru.GeminiBulut,
                2 => AiSaglayiciTuru.OpenAiBulut,
                3 => AiSaglayiciTuru.GroqBulut,
                4 => AiSaglayiciTuru.DeepSeekBulut,
                5 => AiSaglayiciTuru.OllamaYerel,
                _ => AiSaglayiciTuru.YerlesikAkilliMotor
            };
            ayar.ModelAdi = _txtModel.Text?.Trim() ?? "gemini-2.5-flash";
            ayar.ApiAnahtari = _txtApiKey.Text?.Trim() ?? "";
            ayar.EndpointUrl = _txtEndpoint.Text?.Trim() ?? "";
            _db.AyarlariKaydet(ayar);

            XtraMessageBox.Show($"Aktif AI motoru '{_cmbSaglayici.Text}' olarak kaydedildi.", "AI Ayarları Güncellendi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void KarsilamaMesajiYaz()
        {
            MesajEkle("Keklik AI", true,
                "Hoş geldiniz! Ben Keklik Kuyumculuk canlı veritabanına bağlı çoklu yapay zeka finans danışmanıyım.\n" +
                "• İsterseniz hemen çevrimdışı yerleşik kuyumcu motoruyla, isterseniz sol alttan Google Gemini, OpenAI GPT, Groq, DeepSeek veya Ollama bağlayarak kullanabilirsiniz.",
                "Sistem Hazır", 0);
        }

        private async Task SoruGonderAsync(string soru)
        {
            string temiz = (soru ?? "").Trim();
            if (string.IsNullOrWhiteSpace(temiz)) return;

            _txtSoru.Text = string.Empty;
            _btnGonder.Enabled = false;
            MesajEkle("Siz", false, temiz, "", 0);

            try
            {
                var yanit = await _ai.DanismanaSorAsync(temiz);
                MesajEkle(yanit.Gonderen, true, yanit.Icerik, yanit.MotorEtiketi, yanit.GecikmeMs);
            }
            catch (Exception ex)
            {
                MesajEkle("Sistem", true, $"AI yanıtı alınırken hata oluştu: {ex.Message}", "Hata", 0);
            }
            finally
            {
                _btnGonder.Enabled = true;
                _txtSoru.Focus();
            }
        }

        private void MesajEkle(string gonderen, bool aiMi, string metin, string motor, long ms)
        {
            _rtbSohbet.SelectionStart = _rtbSohbet.TextLength;
            _rtbSohbet.SelectionLength = 0;

            _rtbSohbet.SelectionFont = new Font("Segoe UI Semibold", 9.2f);
            _rtbSohbet.SelectionColor = aiMi ? TemaPaleti.Altin : TemaPaleti.Mavi;
            string ek = aiMi && !string.IsNullOrWhiteSpace(motor) ? $"  [{motor} • {ms} ms]" : "";
            _rtbSohbet.AppendText($"\n{gonderen}  •  {DateTime.Now:HH:mm:ss}{ek}\n");

            _rtbSohbet.SelectionFont = new Font("Segoe UI", 9.4f);
            _rtbSohbet.SelectionColor = TemaPaleti.MetinAna;
            _rtbSohbet.AppendText(metin + "\n");

            _rtbSohbet.SelectionColor = TemaPaleti.Kenarlik;
            _rtbSohbet.AppendText("────────────────────────────────────────────────────────────────────\n");
            _rtbSohbet.ScrollToCaret();
        }
    }
}
