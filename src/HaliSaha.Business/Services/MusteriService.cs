using System.Text.RegularExpressions;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.Data.Security;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace HaliSaha.Business.Services;

public class MusteriService : IMusteriService
{
    private const int TelefonUzunlugu = 10;
    private readonly HaliSahaDbContext _db;

    public MusteriService(HaliSahaDbContext db) => _db = db;

    public Task<List<Musteri>> ListeleAsync() =>
        Gorunen().AsNoTracking().Where(x => x.Aktif).OrderBy(x => x.AdSoyad).ToListAsync();

    public Task<Musteri?> GetirAsync(int id) => Gorunen().FirstOrDefaultAsync(x => x.Id == id);

    /// <summary>Sahibin oturumunda yalnızca o halı sahanın müşterileri; bağ kaydındaki not da birlikte gelir.</summary>
    private IQueryable<Musteri> Gorunen()
    {
        var q = _db.Musteriler.Include(x => x.Isletmeler);
        return _db.IsletmeId is { } isletmeId ? q.Where(x => x.Isletmeler.Any(b => b.IsletmeId == isletmeId)) : q;
    }

    private async Task<Musteri?> TelefonlaGetirAsync(string telefon)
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
        AuthService.SifreDogrula(sifre);

        takimAdi = string.IsNullOrWhiteSpace(takimAdi) ? null : takimAdi.Trim();
        var mevcut = await TelefonlaGetirAsync(telefon);
        if (mevcut is not null)
        {
            if (!string.IsNullOrEmpty(mevcut.SifreHash))
                throw new BusinessException("Bu telefon numarası ile zaten bir hesap var.");

            // Telefonla yer ayırtmış müşteri: ad eşleşirse mevcut kaydına şifre tanımlanır.
            if (!string.Equals(mevcut.AdSoyad.Trim(), adSoyad.Trim(), StringComparison.CurrentCultureIgnoreCase))
                throw new BusinessException("Bu numara bir halı sahada farklı bir adla kayıtlı. Lütfen halı sahaya başvurun.");

            mevcut.SifreHash = SifreHasher.Hashle(sifre);
            mevcut.TakimAdi ??= takimAdi;
            await KaydetAsync();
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
        await KaydetAsync();
        return musteri;
    }

    public async Task<Musteri> ArayanMusteriAsync(string adSoyad, string telefon)
    {
        if (string.IsNullOrWhiteSpace(adSoyad)) throw new BusinessException("Ad soyad zorunludur.");
        TelefonDogrula(telefon);
        if (await TelefonlaGetirAsync(telefon) is { } kayitli) return kayitli;

        var musteri = new Musteri { AdSoyad = adSoyad.Trim(), Telefon = FormatTelefon(telefon) };
        _db.Musteriler.Add(musteri);
        await KaydetAsync();
        return musteri;
    }

    public async Task GuncelleAsync(Musteri musteri)
    {
        try
        {
            await DogrulaAsync(musteri);
        }
        catch (BusinessException)
        {
            _db.ChangeTracker.Clear(); // Reddedilen değişiklik sonraki kayıtta yazılmasın
            throw;
        }

        _db.Musteriler.Update(musteri);
        await KaydetAsync();
    }

    /// <summary>İki kişi aynı anda aynı numarayı kaydederse ikincisini veritabanındaki benzersiz indeks durdurur.</summary>
    private async Task KaydetAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            _db.ChangeTracker.Clear();
            throw new BusinessException("Bu telefon numarası zaten kayıtlı.");
        }
    }

    public async Task NotKaydetAsync(int musteriId, string? not)
    {
        var bag = await _db.IsletmeMusterileri.FirstOrDefaultAsync(x => x.MusteriId == musteriId && x.IsletmeId == _db.IsletmeId)
                  ?? throw new BusinessException("Müşteri bulunamadı.");
        bag.Notlar = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
        await _db.SaveChangesAsync();
    }

    public async Task ListedenCikarAsync(int id)
    {
        if (_db.IsletmeId is not { } isletmeId) throw new BusinessException("Bu işlemi yalnızca halı saha sahibi yapabilir.");
        var musteri = await GetirAsync(id) ?? throw new BusinessException("Müşteri bulunamadı.");
        await YaklasanMacKontrolAsync(id);
        // Kendi hesabı olmayan ve başka halı sahada kaydı bulunmayan müşteri pasif olur, numarası boşa çıkar.
        if (musteri.SifreHash is null &&
            !await _db.IsletmeMusterileri.IgnoreQueryFilters().AnyAsync(x => x.MusteriId == id && x.IsletmeId != isletmeId))
            musteri.Aktif = false;
        _db.IsletmeMusterileri.Remove(musteri.Isletmeler.Single(x => x.IsletmeId == isletmeId));
        await _db.SaveChangesAsync();
    }

    /// <summary>Sahibin oturumunda kendi halı sahasındaki, süper adminde bütün halı sahalardaki maçlara bakılır.</summary>
    private async Task YaklasanMacKontrolAsync(int musteriId)
    {
        var (bugun, saat) = (DateTime.Today, DateTime.Now.TimeOfDay);
        if (await _db.Rezervasyonlar.AnyAsync(x => x.MusteriId == musteriId && x.Durum != RezervasyonDurumu.Iptal
                && (x.Tarih > bugun || (x.Tarih == bugun && x.BitisSaati > saat))))
            throw new BusinessException("Müşterinin yaklaşan rezervasyonu var. Önce rezervasyonun iptal edilmesi gerekir.");
    }

    public Task<List<MusteriOzeti>> HesaplarAsync()
    {
        _db.SuperAdminGerekli();
        return _db.Musteriler.AsNoTracking()
            .OrderBy(x => x.AdSoyad)
            .Select(x => new MusteriOzeti
            {
                Id = x.Id, AdSoyad = x.AdSoyad, Telefon = x.Telefon, TakimAdi = x.TakimAdi,
                Aktif = x.Aktif, KayitTarihi = x.OlusturmaTarihi,
                HaliSahalar = x.Isletmeler.OrderBy(b => b.Isletme.Ad).Select(b => b.Isletme.Ad).ToList(),
                MacSayisi = x.Rezervasyonlar.Count(r => r.Durum != RezervasyonDurumu.Iptal)
            })
            .ToListAsync();
    }

    public async Task HesapDurumuAsync(int id, bool aktif)
    {
        _db.SuperAdminGerekli();
        var musteri = await GetirAsync(id) ?? throw new BusinessException("Müşteri bulunamadı.");
        if (!aktif) await YaklasanMacKontrolAsync(id);
        musteri.Aktif = aktif;
        await KaydetAsync(); // Numara bu arada başka hesaba verildiyse açılamaz
    }

    public async Task SifreBelirleAsync(int id, string sifre)
    {
        _db.SuperAdminGerekli();
        var musteri = await GetirAsync(id) ?? throw new BusinessException("Müşteri bulunamadı.");
        AuthService.SifreDogrula(sifre);
        musteri.SifreHash = SifreHasher.Hashle(sifre);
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
        if (_db.IsletmeId is not null && musteri.SifreHash is not null)
            throw new BusinessException("Müşterinin kendi hesabı var. Bilgilerini yalnızca kendisi değiştirebilir.");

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
