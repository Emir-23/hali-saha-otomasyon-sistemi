using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IUrunService
{
    Task<List<Urun>> ListeleAsync(bool sadeceAktif = true, int? isletmeId = null);
    Task<Urun?> GetirAsync(int id);
    Task<Urun> EkleAsync(Urun urun);
    Task GuncelleAsync(Urun urun);
    Task<List<Urun>> KritikStokListeleAsync();
}
