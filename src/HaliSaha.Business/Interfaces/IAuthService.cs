using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IAuthService
{
    /// <summary>Süper admin ve halı saha sahibi girişi.</summary>
    Task<Kullanici?> GirisYapAsync(string kullaniciAdi, string sifre);
    Task SifreDegistirAsync(int kullaniciId, string mevcut, string yeni);
}
