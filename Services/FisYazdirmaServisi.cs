using System.IO;
using System.Windows.Forms;
using AureliaAI_Kuyumculuk.Data;
using AureliaAI_Kuyumculuk.Forms;
using AureliaAI_Kuyumculuk.Models;
using AureliaAI_Kuyumculuk.Reports;
using DevExpress.XtraReports.UI;

namespace AureliaAI_Kuyumculuk.Services
{
    public sealed class FisYazdirmaServisi
    {
        private readonly IVeritabaniServisi _db;

        public FisYazdirmaServisi(IVeritabaniServisi db)
        {
            _db = db;
        }

        /// <summary>
        /// Üstünde kırmızı değerlendirme uyarısı olmayan lüks çift-QR fatura önizlemesini açar;
        /// isteğe bağlı DevExpress XtraReport görünümünü de tek tıkla sunar.
        /// </summary>
        public void FisiOnizle(Satis satis)
        {
            if (satis == null) return;
            if (satis.Kalemler.Count == 0 && satis.Id > 0)
                satis = _db.SatisDetayGetir(satis.Id) ?? satis;

            var ayar = _db.AyarlariGetir();
            var bmp = LuksFaturaOnizlemeForm.FaturaGorseliCiz(satis, ayar);
            using var form = new LuksFaturaOnizlemeForm(
                $"KEKLİK KUYUMCULUK — Fatura Önizleme ({satis.FisNo})",
                bmp,
                satis.FisNo,
                () =>
                {
                    using var rapor = new SatisFisiRaporu(satis, ayar);
                    using var arac = new ReportPrintTool(rapor);
                    arac.ShowPreviewDialog();
                });
            form.ShowDialog();
        }

        public string PdfOlarakKaydet(Satis satis, IWin32Window sahip = null)
        {
            if (satis == null) return null;
            if (satis.Kalemler.Count == 0 && satis.Id > 0)
                satis = _db.SatisDetayGetir(satis.Id) ?? satis;

            using var sfd = new SaveFileDialog
            {
                Title = "Satış Faturasını Yüksek Kalite Görsel / PDF Olarak Kaydet",
                Filter = "Yüksek Kalite PNG Fatura (Filigransız)|*.png|DevExpress XtraReport PDF|*.pdf",
                FileName = $"{satis.FisNo}.png"
            };

            if (sfd.ShowDialog(sahip) != DialogResult.OK) return null;

            var ayar = _db.AyarlariGetir();
            if (Path.GetExtension(sfd.FileName).Equals(".pdf", System.StringComparison.OrdinalIgnoreCase))
            {
                using var rapor = new SatisFisiRaporu(satis, ayar);
                rapor.ExportToPdf(sfd.FileName);
            }
            else
            {
                using var bmp = LuksFaturaOnizlemeForm.FaturaGorseliCiz(satis, ayar);
                bmp.Save(sfd.FileName, System.Drawing.Imaging.ImageFormat.Png);
            }
            return Path.GetFullPath(sfd.FileName);
        }

        public void ZRaporuOnizle(string yetkiliAdi)
        {
            var ozet = _db.GunlukOzetGetir();
            var urunler = _db.TumAltinUrunleriniGetir();
            var satislar = _db.SatislariGetir(50);
            var ayar = _db.AyarlariGetir();

            var bmp = LuksFaturaOnizlemeForm.ZRaporuGorseliCiz(ozet, urunler, satislar, yetkiliAdi);
            using var form = new LuksFaturaOnizlemeForm(
                $"KEKLİK KUYUMCULUK — Gün Sonu Z-Raporu ({System.DateTime.Now:dd.MM.yyyy})",
                bmp,
                $"Keklik_ZRaporu_{System.DateTime.Now:yyyyMMdd}",
                () =>
                {
                    using var rapor = new GunSonuZRaporu(ozet, urunler, satislar, ayar, yetkiliAdi);
                    using var arac = new ReportPrintTool(rapor);
                    arac.ShowPreviewDialog();
                });
            form.ShowDialog();
        }
    }
}
