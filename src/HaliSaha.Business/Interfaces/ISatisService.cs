using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Interfaces;

public interface ISatisService
{
    Task<List<Satis>> ListeleAsync(DateTime? baslangic = null, DateTime? bitis = null);
    /// <param name="odemeTipi">null ise satış ödenmemiş kaydedilir ve kasadan tahsil edilir.</param>
    Task<Satis> SatisYapAsync(int? musteriId, int? rezervasyonId, int? kullaniciId,
        List<(int UrunId, int Adet)> kalemler, OdemeTipi? odemeTipi);
}
