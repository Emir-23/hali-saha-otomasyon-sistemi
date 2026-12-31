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

public class IsletmeService : IIsletmeService
{
    private readonly HaliSahaDbContext _db;

    public IsletmeService(HaliSahaDbContext db) => _db = db;

    public Task<List<Isletme>> ListeleAsync() =>
        _db.Isletmeler.AsNoTracking().Where(x => x.Aktif).OrderBy(x => x.Ad).ToListAsync();

    public Task<Isletme?> GetirAsync(int id) => _db.Isletmeler.FirstOrDefaultAsync(x => x.Id == id);

    public async Task GuncelleAsync(Isletme isletme)
    {
        if (_db.IsletmeId is { } kendi && kendi != isletme.Id)
            throw new BusinessException("Yalnızca kendi halı sahanızı düzenleyebilirsiniz.");
        try
        {
            Dogrula(isletme.Ad, isletme.Telefon);
        }
        catch (BusinessException)
        {
            _db.ChangeTracker.Clear(); // Reddedilen değişiklik sonraki kayıtta yazılmasın
            throw;
        }

        _db.Isletmeler.Update(isletme);
        await _db.SaveChangesAsync();
    }

    public async Task<List<IsletmeOzeti>> OzetlerAsync(DateTime baslangic, DateTime bitis)
    {
        _db.SuperAdminGerekli();
        var (bas, son, bugun, simdi) = (baslangic.Date, bitis.Date.AddDays(1), DateTime.Today, DateTime.Now);

        var isletmeler = await _db.Isletmeler.AsNoTracking()
            .Include(x => x.Sahalar)
            .Include(x => x.Kullanicilar)
            .AsSplitQuery()
            .OrderBy(x => x.Ad)
            .ToListAsync();
        var maclar = await _db.Rezervasyonlar.AsNoTracking()
            .Where(x => x.Durum != RezervasyonDurumu.Iptal && (x.Tarih >= bugun || (x.Tarih >= bas && x.Tarih < son)))
            .Select(x => new { x.Saha.IsletmeId, x.Tarih, x.BaslangicSaati })
            .ToListAsync();
        var odemeler = await _db.Odemeler
            .Where(x => x.Aktif && x.Tutar > 0 && x.OdemeTarihi >= bas && x.OdemeTarihi < son)
            .GroupBy(x => x.IsletmeId)
            .Select(g => new { IsletmeId = g.Key, Toplam = g.Sum(x => x.Tutar) })
            .ToDictionaryAsync(x => x.IsletmeId, x => x.Toplam);
        var musteriler = await _db.IsletmeMusterileri
            .Where(x => x.Musteri.Aktif)
            .GroupBy(x => x.IsletmeId)
            .Select(g => new { IsletmeId = g.Key, Adet = g.Count() })
            .ToDictionaryAsync(x => x.IsletmeId, x => x.Adet);

        return isletmeler.Select(x =>
        {
            var sahip = Sahip(x);
            var kendi = maclar.Where(m => m.IsletmeId == x.Id).ToList();
            return new IsletmeOzeti
            {
                IsletmeId = x.Id, Ad = x.Ad, Adres = x.Adres, Telefon = x.Telefon, Aktif = x.Aktif,
                SahipAdSoyad = sahip?.AdSoyad ?? "", KullaniciAdi = sahip?.KullaniciAdi ?? "",
                SahaSayisi = x.Sahalar.Count(s => s.Aktif),
                MusteriSayisi = musteriler.GetValueOrDefault(x.Id),
                BugunMac = kendi.Count(m => m.Tarih.Date == bugun),
                DonemMac = kendi.Count(m => m.Tarih >= bas && m.Tarih < son),
                DonemOdeme = odemeler.GetValueOrDefault(x.Id),
                YaklasanMac = kendi.Count(m => m.Tarih.Date + m.BaslangicSaati > simdi)
            };
        }).ToList();
    }

    public async Task<Isletme> KaydetAsync(IsletmeBilgisi bilgi)
    {
        _db.SuperAdminGerekli();
        Dogrula(bilgi.Ad, bilgi.Telefon);
        if (string.IsNullOrWhiteSpace(bilgi.SahipAdSoyad)) throw new BusinessException("Sahibinin adını yazın.");
        var kullaniciAdi = bilgi.KullaniciAdi.Trim();
        if (kullaniciAdi.Length < 3 || kullaniciAdi.Any(char.IsWhiteSpace))
            throw new BusinessException("Kullanıcı adı en az 3 karakter olmalı ve boşluk içermemelidir.");

        _db.ChangeTracker.Clear();
        var isletme = bilgi.IsletmeId is { } id
            ? await _db.Isletmeler.Include(x => x.Kullanicilar).FirstOrDefaultAsync(x => x.Id == id)
              ?? throw new BusinessException("Halı saha bulunamadı.")
            : new Isletme();
        var sahip = Sahip(isletme);
        if (sahip is null || !string.IsNullOrEmpty(bilgi.Sifre)) AuthService.SifreDogrula(bilgi.Sifre);
        if (await _db.Kullanicilar.AnyAsync(x => x.KullaniciAdi == kullaniciAdi && x.Id != (sahip == null ? 0 : sahip.Id)))
            throw new BusinessException("Bu kullanıcı adı kullanılıyor. Başka bir ad yazın.");

        if (sahip is null) isletme.Kullanicilar.Add(sahip = new Kullanici { Rol = KullaniciRol.HaliSahaSahibi });
        (isletme.Ad, isletme.Adres, isletme.Telefon) = (bilgi.Ad.Trim(), BosIseNull(bilgi.Adres), BosIseNull(bilgi.Telefon));
        (sahip.AdSoyad, sahip.KullaniciAdi) = (bilgi.SahipAdSoyad.Trim(), kullaniciAdi);
        if (!string.IsNullOrEmpty(bilgi.Sifre)) sahip.SifreHash = SifreHasher.Hashle(bilgi.Sifre);

        if (isletme.Id == 0) _db.Isletmeler.Add(isletme);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            _db.ChangeTracker.Clear();
            throw new BusinessException("Bu kullanıcı adı kullanılıyor. Başka bir ad yazın.");
        }
        return isletme;
    }

    public async Task DurumDegistirAsync(int id, bool aktif)
    {
        _db.SuperAdminGerekli();
        var isletme = await GetirAsync(id) ?? throw new BusinessException("Halı saha bulunamadı.");
        isletme.Aktif = aktif;
        await _db.SaveChangesAsync();
    }

    private static Kullanici? Sahip(Isletme isletme) =>
        isletme.Kullanicilar.Where(x => x.Aktif && x.Rol == KullaniciRol.HaliSahaSahibi).MinBy(x => x.Id);

    private static void Dogrula(string ad, string? telefon)
    {
        if (string.IsNullOrWhiteSpace(ad)) throw new BusinessException("Halı sahanın adını yazın.");
        if (!string.IsNullOrWhiteSpace(telefon) && MusteriService.NormalizeTelefon(telefon).Length != 10)
            throw new BusinessException("Telefon numarası geçersiz. Örnek: 0424 111 22 33");
    }

    private static string? BosIseNull(string? metin) => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}
