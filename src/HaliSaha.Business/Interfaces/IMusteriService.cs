using HaliSaha.Business.Models;
using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Interfaces;

public interface IMusteriService
{
    /// <summary>Halı saha sahibi yalnızca kendi müşterilerini görür.</summary>
    Task<List<Musteri>> ListeleAsync();
    Task<Musteri?> GetirAsync(int id);
    Task<Musteri?> GirisYapAsync(string telefon, string sifre);
    Task<Musteri> KayitOlAsync(string adSoyad, string telefon, string sifre, string? takimAdi = null);

    /// <summary>
    /// Telefonla yer ayırtan kişi: numara kayıtlıysa o müşteri döner, değilse şifresiz bir kayıt açılır.
    /// Halı sahanın müşteri listesine rezervasyonu kaydedilince girer.
    /// </summary>
    Task<Musteri> ArayanMusteriAsync(string adSoyad, string telefon);

    /// <summary>Kendi hesabı olan müşterinin bilgilerini yalnızca kendisi değiştirebilir.</summary>
    Task GuncelleAsync(Musteri musteri);

    /// <summary>Halı sahanın müşteri için tuttuğu not; diğer halı sahalar görmez.</summary>
    Task NotKaydetAsync(int musteriId, string? not);

    /// <summary>Müşteriyi halı sahanın listesinden çıkarır. Müşterinin kendi hesabı varsa hesabı açık kalır.</summary>
    Task ListedenCikarAsync(int id);

    /// <summary>Süper admin: bütün müşteri hesapları.</summary>
    Task<List<MusteriOzeti>> HesaplarAsync();
    Task HesapDurumuAsync(int id, bool aktif);
    Task SifreBelirleAsync(int id, string sifre);
}
