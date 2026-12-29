using System.Threading;
using System.Threading.Tasks;
using AureliaAI_Kuyumculuk.Models;

namespace AureliaAI_Kuyumculuk.Services
{
    public interface IKurServisi
    {
        Task<KurGuncellemeSonucu> CanliKurlariGuncelleAsync(CancellationToken ct = default);
        KurGuncellemeSonucu PiyasaSimulasyonuUygula();
    }
}
