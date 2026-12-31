using HaliSaha.Business.Exceptions;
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
            .Include(x => x.Isletme)
            .FirstOrDefaultAsync(x => x.Aktif && x.KullaniciAdi == kullaniciAdi);
        if (kullanici is null || !SifreHasher.Dogrula(sifre, kullanici.SifreHash))
            return null;
        if (kullanici.Isletme is { Aktif: false })
            throw new BusinessException("Halı sahanız kapatılmış. Açılması için süper admine başvurun.");

        if (SifreHasher.EskiBicimMi(kullanici.SifreHash))
        {
            kullanici.SifreHash = SifreHasher.Hashle(sifre);
            await _db.SaveChangesAsync();
        }

        return kullanici;
    }

    public async Task SifreDegistirAsync(int kullaniciId, string mevcut, string yeni)
    {
        var kullanici = await _db.Kullanicilar.FirstOrDefaultAsync(x => x.Id == kullaniciId && x.Aktif)
                        ?? throw new BusinessException("Hesap bulunamadı.");
        if (!SifreHasher.Dogrula(mevcut, kullanici.SifreHash))
            throw new BusinessException("Şu anki şifreniz hatalı.");
        SifreDogrula(yeni);
        kullanici.SifreHash = SifreHasher.Hashle(yeni);
        await _db.SaveChangesAsync();
    }

    public static void SifreDogrula(string? sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 6)
            throw new BusinessException("Şifre en az 6 karakter olmalıdır.");
    }
}
