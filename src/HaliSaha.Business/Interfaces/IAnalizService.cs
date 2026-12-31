using HaliSaha.Business.Models;

namespace HaliSaha.Business.Interfaces;

public interface IAnalizService
{
    Task<SahaDolulukOzeti> GunlukDolulukAsync(int sahaId, DateTime tarih);
    Task<List<SahaDolulukOzeti>> TumSahalarGunlukAsync(DateTime tarih);
    Task<DonemAnalizOzeti> DonemOzetiAsync(DateTime baslangic, DateTime bitis);
}
