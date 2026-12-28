using System.Text.RegularExpressions;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class MusteriService : IMusteriService
{
    private const int TelefonUzunlugu = 10;
    private readonly HaliSahaDbContext _db;

    public MusteriService(HaliSahaDbContext db) => _db = db;

    public async Task<List<Musteri>> ListeleAsync(string? arama = null)
    {
        var q = _db.Musteriler.AsNoTracking().Where(x => x.Aktif);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            arama = arama.Trim();
            var rakam = NormalizeTelefon(arama);
            // Kayıtlı telefonlar boşluklu olabilir; rakamlar boşluksuz karşılaştırılır.
            q = rakam.Length >= 3
                ? q.Where(x => x.AdSoyad.Contains(arama) || x.Telefon.Replace(" ", "").Contains(rakam))
                : q.Where(x => x.AdSoyad.Contains(arama) || x.Telefon.Contains(arama));
        }

        return await q.OrderBy(x => x.AdSoyad).ToListAsync();
    }

    public Task<Musteri?> GetirAsync(int id) =>
        _db.Musteriler.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Musteri?> TelefonlaGetirAsync(string telefon)
    {
        var norm = NormalizeTelefon(telefon);
        if (norm.Length != TelefonUzunlugu) return null;

        var adaylar = await _db.Musteriler
            .Where(x => x.Aktif && x.Telefon
                .Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "")
                .EndsWith(norm))
            .OrderBy(x => x.Id)
            .ToListAsync();
        return adaylar.FirstOrDefault(x => NormalizeTelefon(x.Telefon) == norm);
    }

    public async Task<Musteri?> GirisYapAsync(string telefon, string sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre)) return null;
        var musteri = await TelefonlaGetirAsync(telefon);
        if (musteri is null || !SifreHasher.Dogrula(sifre, musteri.SifreHash)) return null;

        if (SifreHasher.EskiBicimMi(musteri.SifreHash!))
        {
            musteri.SifreHash = SifreHasher.Hashle(sifre);
            await _db.SaveChangesAsync();
        }

        return musteri;
    }

    public async Task<Musteri> KayitOlAsync(string adSoyad, string telefon, string sifre, string? takimAdi = null)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
            throw new BusinessException("Ad soyad zorunludur.");
        TelefonDogrula(telefon);
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 6)
            throw new BusinessException("Şifre en az 6 karakter olmalıdır.");

        takimAdi = string.IsNullOrWhiteSpace(takimAdi) ? null : takimAdi.Trim();
        var mevcut = await TelefonlaGetirAsync(telefon);
        if (mevcut is not null)
        {
            if (!string.IsNullOrEmpty(mevcut.SifreHash))
                throw new BusinessException("Bu telefon numarası ile zaten bir hesap var.");

            // Tezgâhta kaydedilmiş müşteri: ad eşleşirse mevcut kaydına şifre tanımlanır.
            if (!string.Equals(mevcut.AdSoyad.Trim(), adSoyad.Trim(), StringComparison.CurrentCultureIgnoreCase))
                throw new BusinessException("Bu numara tesiste farklı bir adla kayıtlı. Lütfen personele başvurun.");

            mevcut.SifreHash = SifreHasher.Hashle(sifre);
            mevcut.TakimAdi ??= takimAdi;
            await _db.SaveChangesAsync();
            return mevcut;
        }

        var musteri = new Musteri
        {
            AdSoyad = adSoyad.Trim(),
            Telefon = FormatTelefon(telefon),
            TakimAdi = takimAdi,
            SifreHash = SifreHasher.Hashle(sifre)
        };
        _db.Musteriler.Add(musteri);
        await _db.SaveChangesAsync();
        return musteri;
    }

    public async Task<Musteri> EkleAsync(Musteri musteri)
    {
        await DogrulaAsync(musteri);
        _db.Musteriler.Add(musteri);
        await _db.SaveChangesAsync();
        return musteri;
    }

    public async Task GuncelleAsync(Musteri musteri)
    {
        await DogrulaAsync(musteri);
        _db.Musteriler.Update(musteri);
        await _db.SaveChangesAsync();
    }

    public async Task PasifYapAsync(int id)
    {
        var musteri = await GetirAsync(id) ?? throw new BusinessException("Müşteri bulunamadı.");
        musteri.Aktif = false;
        await _db.SaveChangesAsync();
    }

    /// <summary>Yalnızca rakamlar; baştaki 0 veya 90 atılır (5321112233).</summary>
    public static string NormalizeTelefon(string? telefon)
    {
        var d = Regex.Replace(telefon ?? "", @"\D", "");
        if (d.Length == 12 && d.StartsWith("90")) return d[2..];
        if (d.Length == 14 && d.StartsWith("0090")) return d[4..];
        return d.Length == 11 && d.StartsWith('0') ? d[1..] : d;
    }

    public static string FormatTelefon(string telefon)
    {
        var d = NormalizeTelefon(telefon);
        return d.Length == TelefonUzunlugu
            ? $"0{d[..3]} {d[3..6]} {d[6..8]} {d[8..]}"
            : telefon.Trim();
    }

    private static void TelefonDogrula(string? telefon)
    {
        if (string.IsNullOrWhiteSpace(telefon))
            throw new BusinessException("Telefon zorunludur.");
        if (NormalizeTelefon(telefon).Length != TelefonUzunlugu)
            throw new BusinessException("Telefon numarası geçersiz. Örnek: 0532 111 22 33");
    }

    private async Task DogrulaAsync(Musteri musteri)
    {
        if (string.IsNullOrWhiteSpace(musteri.AdSoyad))
            throw new BusinessException("Ad soyad zorunludur.");
        TelefonDogrula(musteri.Telefon);

        var norm = NormalizeTelefon(musteri.Telefon);
        var digerleri = await _db.Musteriler.AsNoTracking()
            .Where(x => x.Aktif && x.Id != musteri.Id)
            .Select(x => new { x.AdSoyad, x.Telefon })
            .ToListAsync();
        var ayni = digerleri.FirstOrDefault(x => NormalizeTelefon(x.Telefon) == norm);
        if (ayni is not null)
            throw new BusinessException($"Bu telefon numarası zaten kayıtlı: {ayni.AdSoyad}.");

        musteri.Telefon = FormatTelefon(musteri.Telefon);
    }
}
