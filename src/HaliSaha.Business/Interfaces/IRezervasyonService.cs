using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IRezervasyonService
{
    /// <summary>Müşterinin bugünden başlayarak rezervasyon yapabildiği gün sayısı.</summary>
    const int MusteriGunSayisi = 7;

    Task<List<Rezervasyon>> ListeleAsync(DateTime tarih);
    Task<List<Rezervasyon>> AralikListeleAsync(DateTime baslangic, DateTime bitis);
    Task<List<Rezervasyon>> MusteriyeGoreListeleAsync(int musteriId);
    /// <summary>Tutar, halı sahanın fiyat ayarına göre burada hesaplanır.</summary>
    Task<Rezervasyon> OlusturAsync(Rezervasyon rezervasyon);
    Task IptalEtAsync(int id);
    /// <summary>Müşterinin kendi, henüz başlamamış rezervasyonunu iptal etmesi.</summary>
    Task MusteriIptalEtAsync(int id, int musteriId);
}
