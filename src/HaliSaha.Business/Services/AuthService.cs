using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class AuthService : IAuthService
{
    private readonly HaliSahaDbContext _db;

    public AuthService(HaliSahaDbContext db) => _db = db;

    public async Task<Kullanici?> GirisYapAsync(string kullaniciAdi, string sifre)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
            return null;

        var kullanici = await _db.Kullanicilar
            .FirstOrDefaultAsync(x => x.Aktif && x.KullaniciAdi == kullaniciAdi);
        if (kullanici is null || !SifreHasher.Dogrula(sifre, kullanici.SifreHash))
            return null;

        if (SifreHasher.EskiBicimMi(kullanici.SifreHash))
        {
            kullanici.SifreHash = SifreHasher.Hashle(sifre);
            await _db.SaveChangesAsync();
        }

        return kullanici;
    }
}
