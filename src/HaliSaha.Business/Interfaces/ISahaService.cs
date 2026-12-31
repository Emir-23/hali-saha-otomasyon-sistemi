using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface ISahaService
{
    /// <param name="isletmeId">Müşterinin seçtiği halı saha. Sahip zaten yalnızca kendi sahalarını görür.</param>
    Task<List<Saha>> ListeleAsync(bool sadeceAktif = true, int? isletmeId = null);
    Task<Saha?> GetirAsync(int id);
    Task<Saha> EkleAsync(Saha saha);
    Task GuncelleAsync(Saha saha);
}
