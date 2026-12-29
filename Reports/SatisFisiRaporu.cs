using System;
using System.Drawing;
using System.Text;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.UI;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.BarCode;
using DevExpress.XtraReports.UI;

namespace AureliaAI_Kuyumculuk.Reports
{
    /// <summary>
    /// DevExpress XtraReport tabanlı, KEKLİK KUYUMCULUK — Zihni Keklik lüks mücevherat faturası & sertifika belgesi.
    /// </summary>
    public sealed class SatisFisiRaporu : XtraReport
    {
        public SatisFisiRaporu(Satis satis, AiAyarlari magaza)
        {
            PaperKind = DXPaperKind.A4;
            Margins = new DXMargins(40, 40, 34, 34);
            Font = new DXFont("Segoe UI", 9.2f);

            Color safSiyah = Color.FromArgb(14, 15, 20);
            Color koyuAntrasit = Color.FromArgb(30, 32, 42);
            Color sampanyaAltin = Color.FromArgb(216, 178, 78);
            Color koyuAltin = Color.FromArgb(168, 128, 36);
            Color fildisiZemin = Color.FromArgb(250, 248, 242);
            Color yumusakKenar = Color.FromArgb(220, 208, 176);
            Color solukGri = Color.FromArgb(105, 110, 122);
            Color satisYesil = Color.FromArgb(52, 202, 128);
            Color bozdurmaKirmizi = Color.FromArgb(232, 96, 96);

            float genislik = 747f;
            bool satisMi = satis.IslemTuru == IslemTuru.Satis;

            decimal toplamHas = 0m;
            foreach (var k in satis.Kalemler)
            {
                decimal katsayi = (k.AltinKodu ?? "").ToUpperInvariant() switch
                {
                    "HAS" => 1.000m, "GRAM" => 0.995m, "BILEZIK22" => 0.916m, "TAKI18" => 0.750m, "TAKI14" => 0.585m,
                    "CEYREK" => 1.607m, "YARIM" => 3.214m, "TAM" => 6.428m, "CUMHURIYET" => 6.615m, "RESAT" => 6.600m,
                    _ => k.Ayar / 24m
                };
                toplamHas += k.Miktar * katsayi;
            }
            toplamHas = Math.Round(toplamHas, 3);

            var headerBand = new ReportHeaderBand { HeightF = 262f };
            var detailBand = new DetailBand { HeightF = 20f };
            var footerBand = new ReportFooterBand { HeightF = 332f };
            Bands.AddRange(new Band[] { headerBand, detailBand, footerBand });

            // 1) ÜST KURUMSAL BANNER (Siyah Kadife + Gerçek Logo + Altın Hat)
            var banner = new XRPanel
            {
                BoundsF = new RectangleF(0, 0, genislik, 124f),
                BackColor = Color.Black,
                Borders = BorderSide.All,
                BorderColor = koyuAltin,
                BorderWidth = 1.8f
            };

            banner.Controls.Add(new XRPictureBox
            {
                BoundsF = new RectangleF(14, 11, 116, 100),
                Sizing = ImageSizeMode.ZoomImage,
                Borders = BorderSide.None,
                ImageSource = new DevExpress.XtraPrinting.Drawing.ImageSource(new Bitmap(AltinGorselDeposu.LogoGetir()))
            });

            banner.Controls.Add(new XRLine
            {
                BoundsF = new RectangleF(142, 18, 2, 88),
                LineDirection = DevExpress.XtraReports.UI.LineDirection.Vertical,
                ForeColor = koyuAltin,
                Borders = BorderSide.None,
                LineWidth = 1.4f
            });

            banner.Controls.Add(Etiket("KEKLİK KUYUMCULUK", 158, 16, 355, 28, new DXFont("Georgia", 17.5f, DXFontStyle.Bold), sampanyaAltin));
            banner.Controls.Add(Etiket("ZİHNİ KEKLİK   •   ELAZIĞ KUYUMCULAR ESNAF ODASI", 158, 46, 360, 18, new DXFont("Segoe UI Semibold", 8.2f), Color.FromArgb(236, 224, 192)));
            banner.Controls.Add(Etiket(
                $"{magaza?.MagazaAdres ?? "İzzetpaşa Mah. Hürriyet Cad. İzzetpaşa Camii Pasajı No: 82/A, Elazığ"}\nTel: {magaza?.MagazaTelefon ?? "0532 516 44 23"}  •  @keklikkuyumculuk  •  Pzt–Cmt 09:00–18:00",
                158, 70, 366, 38, new DXFont("Segoe UI", 7.6f), Color.FromArgb(186, 190, 200), multiline: true));

            var belgeRozet = new XRPanel
            {
                BoundsF = new RectangleF(534, 18, 198, 88),
                BackColor = Color.FromArgb(22, 23, 30),
                Borders = BorderSide.All,
                BorderColor = koyuAltin,
                BorderWidth = 1.2f
            };
            belgeRozet.Controls.Add(Etiket(satisMi ? "SATIŞ FATURASI" : "BOZDURMA MAKBUZU", 6, 8, 186, 24,
                new DXFont("Segoe UI", 10.5f, DXFontStyle.Bold), satisMi ? satisYesil : bozdurmaKirmizi, TextAlignment.MiddleCenter));
            belgeRozet.Controls.Add(Etiket(satisMi ? "AYAR & ORİJİNALLİK BELGESİ" : "SARRAFİYE / HURDA ALIM BELGESİ", 6, 31, 186, 15,
                new DXFont("Segoe UI", 6.8f), sampanyaAltin, TextAlignment.MiddleCenter));
            belgeRozet.Controls.Add(new XRLine { BoundsF = new RectangleF(18, 50, 162, 2), ForeColor = Color.FromArgb(80, 68, 40), Borders = BorderSide.None });
            belgeRozet.Controls.Add(Etiket(satis.FisNo, 6, 55, 186, 24,
                new DXFont("Consolas", 10.5f, DXFontStyle.Bold), Color.White, TextAlignment.MiddleCenter));
            banner.Controls.Add(belgeRozet);
            headerBand.Controls.Add(banner);

            headerBand.Controls.Add(new XRLine { BoundsF = new RectangleF(0, 128, genislik, 3), ForeColor = sampanyaAltin, LineWidth = 2f });

            // 2) ÇİFT SÜTUNLU MÜŞTERİ & BELGE BİLGİ KARTLARI
            var solBilgi = new XRPanel
            {
                BoundsF = new RectangleF(0, 142, 364, 106),
                BackColor = fildisiZemin,
                Borders = BorderSide.All,
                BorderColor = yumusakKenar
            };
            solBilgi.Controls.Add(new XRPanel { BoundsF = new RectangleF(0, 0, 5, 106), BackColor = koyuAltin, Borders = BorderSide.None });
            solBilgi.Controls.Add(Etiket("SAYIN MÜŞTERİ", 18, 10, 220, 16, new DXFont("Segoe UI Semibold", 7.6f), koyuAltin));
            solBilgi.Controls.Add(Etiket(satis.MusteriAdi, 18, 28, 334, 24, new DXFont("Georgia", 12.2f, DXFontStyle.Bold), safSiyah));
            solBilgi.Controls.Add(Etiket(
                $"Telefon : {(string.IsNullOrWhiteSpace(satis.MusteriTelefon) ? "-" : satis.MusteriTelefon)}\nNot        : {(string.IsNullOrWhiteSpace(satis.Aciklama) ? "Standart mağaza teslimi" : satis.Aciklama)}",
                18, 56, 334, 40, new DXFont("Segoe UI", 8.5f), koyuAntrasit, multiline: true));
            headerBand.Controls.Add(solBilgi);

            var sagBilgi = new XRPanel
            {
                BoundsF = new RectangleF(383, 142, 364, 106),
                BackColor = fildisiZemin,
                Borders = BorderSide.All,
                BorderColor = yumusakKenar
            };
            sagBilgi.Controls.Add(new XRPanel { BoundsF = new RectangleF(0, 0, 5, 106), BackColor = safSiyah, Borders = BorderSide.None });
            sagBilgi.Controls.Add(Etiket("BELGE & İŞLEM DETAYLARI", 18, 10, 240, 16, new DXFont("Segoe UI Semibold", 7.6f), koyuAltin));
            sagBilgi.Controls.Add(Etiket("Tarih / Saat:\nÖdeme Şekli:\nNet Has Karşılığı:\nYetkili Kasiyer:", 18, 29, 122, 68,
                new DXFont("Segoe UI Semibold", 8.4f), solukGri, multiline: true));
            sagBilgi.Controls.Add(Etiket($"{satis.Tarih:dd.MM.yyyy  HH:mm:ss}\n{satis.OdemeYontemiMetni}\n{toplamHas:N3} gr (24K Has)\n{satis.KasiyerAdi}",
                142, 29, 208, 68, new DXFont("Segoe UI Semibold", 8.4f), safSiyah, TextAlignment.TopRight, multiline: true));
            headerBand.Controls.Add(sagBilgi);

            // 3) FERAH 8 SÜTUNLU KALEM TABLOSU
            float[] sutunW = { 28f, 196f, 48f, 84f, 75f, 104f, 94f, 118f };
            string[] basliklar = { "#", "Altın / Ürün Türü", "Ayar", "Miktar", "Has (gr)", "Birim Kur", "İşçilik", "Toplam Tutar" };

            var tablo = new XRTable
            {
                BoundsF = new RectangleF(0, 2f, genislik, 34f + (satis.Kalemler.Count * 33f)),
                Borders = BorderSide.All,
                BorderColor = yumusakKenar
            };

            var headRow = new XRTableRow { HeightF = 34f, BackColor = safSiyah, ForeColor = sampanyaAltin };
            for (int i = 0; i < basliklar.Length; i++)
            {
                headRow.Cells.Add(new XRTableCell
                {
                    Text = basliklar[i],
                    WidthF = sutunW[i],
                    Font = new DXFont("Segoe UI Semibold", 8.6f),
                    Padding = new PaddingInfo(6, 6, 4, 4),
                    TextAlignment = i == 0 || i == 2 ? TextAlignment.MiddleCenter : (i >= 3 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft)
                });
            }
            tablo.Rows.Add(headRow);

            for (int r = 0; r < satis.Kalemler.Count; r++)
            {
                var k = satis.Kalemler[r];
                decimal kats = (k.AltinKodu ?? "").ToUpperInvariant() switch
                {
                    "HAS" => 1.000m, "GRAM" => 0.995m, "BILEZIK22" => 0.916m, "TAKI18" => 0.750m, "TAKI14" => 0.585m,
                    "CEYREK" => 1.607m, "YARIM" => 3.214m, "TAM" => 6.428m, "CUMHURIYET" => 6.615m, "RESAT" => 6.600m,
                    _ => k.Ayar / 24m
                };
                decimal kalemHas = Math.Round(k.Miktar * kats, 3);
                string miktarStr = k.Birim == "Adet" ? $"{k.Miktar:N0} Adet" : $"{k.Miktar:N2} gr";
                string iscStr = k.IscilikTutari > 0 ? $"{k.IscilikTutari:N2} ₺" : "-";

                var row = new XRTableRow
                {
                    HeightF = 33f,
                    BackColor = r % 2 == 1 ? fildisiZemin : Color.White,
                    ForeColor = safSiyah
                };

                string[] vals = { (r + 1).ToString(), k.AltinAdi, $"{k.Ayar}K", miktarStr, $"{kalemHas:N2} gr", $"{k.BirimFiyat:N2} ₺", iscStr, $"{k.GenelTutar:N2} ₺" };
                for (int i = 0; i < vals.Length; i++)
                {
                    row.Cells.Add(new XRTableCell
                    {
                        Text = vals[i],
                        WidthF = sutunW[i],
                        Font = new DXFont("Segoe UI", 8.8f, i == 7 ? DXFontStyle.Bold : DXFontStyle.Regular),
                        Padding = new PaddingInfo(6, 6, 4, 4),
                        TextAlignment = i == 0 || i == 2 ? TextAlignment.MiddleCenter : (i >= 3 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft)
                    });
                }
                tablo.Rows.Add(row);
            }

            detailBand.HeightF = tablo.HeightF + 16f;
            detailBand.Controls.Add(tablo);

            // 4) ALT BÖLÜM: ÇİFT QR KOD + LÜKS ÖZET KUTUSU
            var qr1Kart = new XRPanel
            {
                BoundsF = new RectangleF(0, 10, 166, 156),
                BackColor = fildisiZemin,
                Borders = BorderSide.All,
                BorderColor = yumusakKenar
            };
            qr1Kart.Controls.Add(new XRBarCode
            {
                BoundsF = new RectangleF(32, 12, 102, 102),
                Borders = BorderSide.None,
                Symbology = new QRCodeGenerator { CompactionMode = QRCodeCompactionMode.Byte, ErrorCorrectionLevel = QRCodeErrorCorrectionLevel.M },
                Text = $"KEKLIK-KUYUMCULUK|FIS:{satis.FisNo}|TUR:{satis.IslemTuru}|TARIH:{satis.Tarih:yyyyMMddHHmm}|TUTAR:{satis.GenelToplam:F2}TL",
                ShowText = false,
                AutoModule = true,
                ForeColor = safSiyah
            });
            qr1Kart.Controls.Add(Etiket("DİJİTAL BELGE DOĞRULAMA\nKeklik Kuyumculuk ERP", 6, 118, 154, 30,
                new DXFont("Segoe UI Semibold", 7.2f), solukGri, TextAlignment.MiddleCenter, multiline: true));
            footerBand.Controls.Add(qr1Kart);

            var qr2Kart = new XRPanel
            {
                BoundsF = new RectangleF(178, 10, 166, 156),
                BackColor = fildisiZemin,
                Borders = BorderSide.All,
                BorderColor = koyuAltin
            };
            qr2Kart.Controls.Add(new XRBarCode
            {
                BoundsF = new RectangleF(32, 12, 102, 102),
                Borders = BorderSide.None,
                Symbology = new QRCodeGenerator { CompactionMode = QRCodeCompactionMode.Byte, ErrorCorrectionLevel = QRCodeErrorCorrectionLevel.M },
                Text = "https://www.instagram.com/keklikkuyumculuk/",
                ShowText = false,
                AutoModule = true,
                ForeColor = safSiyah
            });
            qr2Kart.Controls.Add(Etiket("INSTAGRAM'DA TAKİP ET\n@keklikkuyumculuk", 6, 118, 154, 30,
                new DXFont("Segoe UI Semibold", 7.4f), koyuAltin, TextAlignment.MiddleCenter, multiline: true));
            footerBand.Controls.Add(qr2Kart);

            var ozetKart = new XRPanel
            {
                BoundsF = new RectangleF(374, 10, 373, 156),
                BackColor = fildisiZemin,
                Borders = BorderSide.All,
                BorderColor = koyuAltin,
                BorderWidth = 1.2f
            };
            string indirimYazi = satis.IndirimTutari > 0 ? $"-{satis.IndirimTutari:N2} ₺" : "0,00 ₺";
            ozetKart.Controls.Add(Etiket("Ara Toplam:\nToplam İşçilik / Hizmet:\nİndirim:\nNet Has Altın Karşılığı:",
                16, 12, 175, 86, new DXFont("Segoe UI", 9.0f), koyuAntrasit, multiline: true));
            ozetKart.Controls.Add(Etiket($"{satis.AraToplam:N2} ₺\n{satis.ToplamIscilik:N2} ₺\n{indirimYazi}\n{toplamHas:N3} gr (24K)",
                195, 12, 162, 86, new DXFont("Segoe UI Semibold", 9.0f), safSiyah, TextAlignment.TopRight, multiline: true));

            var genelSerit = new XRPanel
            {
                BoundsF = new RectangleF(0, 106, 373, 50),
                BackColor = safSiyah,
                Borders = BorderSide.Top,
                BorderColor = sampanyaAltin,
                BorderWidth = 2f
            };
            genelSerit.Controls.Add(Etiket("GENEL TOPLAM", 16, 11, 150, 28,
                new DXFont("Georgia", 11.2f, DXFontStyle.Bold), sampanyaAltin, TextAlignment.MiddleLeft));
            genelSerit.Controls.Add(Etiket($"{satis.GenelToplam:N2} ₺", 170, 9, 187, 32,
                new DXFont("Segoe UI", 14.5f, DXFontStyle.Bold), Color.White, TextAlignment.MiddleRight));
            ozetKart.Controls.Add(genelSerit);
            footerBand.Controls.Add(ozetKart);

            // Yazıyla Tutar Şeridi
            var yaziBand = new XRPanel
            {
                BoundsF = new RectangleF(0, 176, genislik, 30),
                BackColor = fildisiZemin,
                Borders = BorderSide.All,
                BorderColor = yumusakKenar
            };
            yaziBand.Controls.Add(Etiket($"Yazıyla Tutar:  Yalnız {TutariYaziyaCevir(satis.GenelToplam)}", 14, 4, genislik - 28, 22,
                new DXFont("Segoe UI Semibold", 8.5f, DXFontStyle.Italic), koyuAntrasit, TextAlignment.MiddleLeft));
            footerBand.Controls.Add(yaziBand);

            // İmza & Kaşe Bölümü
            footerBand.Controls.Add(Etiket("KEKLİK KUYUMCULUK — YETKİLİ KAŞE & İMZA", 0, 220, 330, 18,
                new DXFont("Segoe UI Semibold", 8.2f), koyuAltin, TextAlignment.MiddleCenter));
            footerBand.Controls.Add(new XRLine { BoundsF = new RectangleF(35, 268, 260, 2), ForeColor = yumusakKenar });

            footerBand.Controls.Add(Etiket("MÜŞTERİ — TESLİM ALAN İMZA", 417, 220, 330, 18,
                new DXFont("Segoe UI Semibold", 8.2f), koyuAltin, TextAlignment.MiddleCenter));
            footerBand.Controls.Add(new XRLine { BoundsF = new RectangleF(452, 268, 260, 2), ForeColor = yumusakKenar });

            // En Alt Kurumsal Garanti Şeridi
            var altBand = new XRPanel
            {
                BoundsF = new RectangleF(0, 290, genislik, 34),
                BackColor = safSiyah,
                Borders = BorderSide.Top,
                BorderColor = sampanyaAltin,
                BorderWidth = 2f
            };
            altBand.Controls.Add(Etiket(
                "KEKLİK KUYUMCULUK — Zihni Keklik   •   İzzetpaşa Camii Pasajı No: 82/A Elazığ   •   Tel: 0532 516 44 23   •   @keklikkuyumculuk",
                10, 6, genislik - 20, 22, new DXFont("Segoe UI", 7.8f), sampanyaAltin, TextAlignment.MiddleCenter));
            footerBand.Controls.Add(altBand);
        }

        private static XRLabel Etiket(
            string metin, float x, float y, float w, float h,
            DXFont font, Color renk,
            TextAlignment hiza = TextAlignment.TopLeft,
            bool multiline = false)
        {
            return new XRLabel
            {
                Text = metin,
                BoundsF = new RectangleF(x, y, w, h),
                Font = font,
                ForeColor = renk,
                TextAlignment = hiza,
                Multiline = multiline,
                Borders = BorderSide.None,
                BackColor = Color.Transparent
            };
        }

        private static string TutariYaziyaCevir(decimal tutar)
        {
            long lira = (long)Math.Floor(Math.Abs(tutar));
            int kurus = (int)Math.Round((Math.Abs(tutar) - lira) * 100m);
            string liraMetin = lira == 0 ? "Sıfır" : SayiYaziya(lira);
            if (kurus > 0)
                return $"{liraMetin} Türk Lirası {SayiYaziya(kurus)} Kuruştur.";
            return $"{liraMetin} Türk Lirasıdır.";
        }

        private static string SayiYaziya(long sayi)
        {
            string[] birler = { "", "Bir", "İki", "Üç", "Dört", "Beş", "Altı", "Yedi", "Sekiz", "Dokuz" };
            string[] onlar = { "", "On", "Yirmi", "Otuz", "Kırk", "Elli", "Altmış", "Yetmiş", "Seksen", "Doksan" };
            string[] binlik = { "", "Bin", "Milyon", "Milyar" };

            var parcalar = new System.Collections.Generic.List<string>();
            int grup = 0;
            while (sayi > 0)
            {
                int uclu = (int)(sayi % 1000);
                if (uclu > 0)
                {
                    var sb = new StringBuilder();
                    int y = uclu / 100;
                    int o = (uclu % 100) / 10;
                    int b = uclu % 10;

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
