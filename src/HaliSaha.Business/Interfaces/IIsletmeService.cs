using HaliSaha.Business.Models;
using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IIsletmeService
{
    /// <summary>Müşterinin seçebileceği, açık halı sahalar.</summary>
    Task<List<Isletme>> ListeleAsync();
    Task<Isletme?> GetirAsync(int id);

    /// <summary>Halı saha sahibinin kendi işletme bilgilerini güncellemesi.</summary>
    Task GuncelleAsync(Isletme isletme);

    /// <summary>Süper adminin genel durumu: bütün halı sahalar, sahipleri ve dönem toplamları.</summary>
    Task<List<IsletmeOzeti>> OzetlerAsync(DateTime baslangic, DateTime bitis);

    /// <summary>Halı sahayı ve sahibinin hesabını birlikte kaydeder. Bilgi.IsletmeId doluysa günceller.</summary>
    Task<Isletme> KaydetAsync(IsletmeBilgisi bilgi);

    /// <summary>Kapatılan halı saha müşteriye görünmez, sahibi giriş yapamaz; kayıtları silinmez.</summary>
    Task DurumDegistirAsync(int id, bool aktif);
}
