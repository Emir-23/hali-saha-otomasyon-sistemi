using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.Business.Interfaces;

public interface IKasaService
{
    Task<List<Odeme>> ListeleAsync(DateTime? baslangic = null, DateTime? bitis = null);
    Task<List<Odeme>> RezervasyonOdemesiAlAsync(int rezervasyonId, decimal tutar, OdemeTipi tip, int? kullaniciId, string? aciklama = null);
    Task<Odeme> ManuelHareketKaydetAsync(decimal tutar, OdemeTipi tip, string aciklama, int? kullaniciId, bool kasaCikisi = false);
}
