using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AureliaAI_Kuyumculuk.Models;

namespace AureliaAI_Kuyumculuk.Services
{
    public interface IYapayZekaServisi
    {
        TrendAnalizSonucu TrendAnaliziYap(string altinKodu);
        string GunlukPiyasaBrifingiOlustur();
        List<AkilliSepetOgesi> AkilliSepetAyristir(string dogalDilKomut);
        Task<AiSohbetMesaji> DanismanaSorAsync(string kullaniciSorusu, CancellationToken ct = default);
    }
}
