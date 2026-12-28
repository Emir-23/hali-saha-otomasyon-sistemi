using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Pricing;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class RezervasyonService : IRezervasyonService
{
    private readonly HaliSahaDbContext _db;

    public RezervasyonService(HaliSahaDbContext db) => _db = db;

    public Task<List<Rezervasyon>> ListeleAsync(DateTime? tarih = null, int? sahaId = null)
    {
        var q = _db.Rezervasyonlar
            .AsNoTracking()
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .Include(x => x.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Odemeler)
            .AsSplitQuery();

        if (tarih.HasValue)
            q = q.Where(x => x.Tarih.Date == tarih.Value.Date);
        if (sahaId.HasValue)
            q = q.Where(x => x.SahaId == sahaId.Value);

        return q.OrderBy(x => x.Tarih).ThenBy(x => x.BaslangicSaati).ThenBy(x => x.Id).ToListAsync();
    }

    public Task<List<Rezervasyon>> MusteriyeGoreListeleAsync(int musteriId) =>
        _db.Rezervasyonlar
            .AsNoTracking()
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .Include(x => x.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Detaylar).ThenInclude(d => d.Urun)
            .AsSplitQuery()
            .Where(x => x.MusteriId == musteriId)
            .OrderByDescending(x => x.Tarih)
            .ThenByDescending(x => x.BaslangicSaati)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

    public Task<Rezervasyon?> GetirAsync(int id) =>
        _db.Rezervasyonlar
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Rezervasyon> OlusturAsync(Rezervasyon rezervasyon, bool yogunSaatFiyati = false)
    {
        if (rezervasyon.BitisSaati <= rezervasyon.BaslangicSaati)
            throw new BusinessException("Bitiş saati başlangıçtan sonra olmalıdır.");

        // Personel, başlamış ama bitmemiş saate kayıt açabilir (kapıdan gelen müşteri). Portal açamaz.
        var portal = rezervasyon.OlusturanKullaniciId is null;
        var sinir = portal ? rezervasyon.BaslangicDateTime : rezervasyon.BitisDateTime;
        if (sinir <= DateTime.Now)
            throw new BusinessException("Geçmiş bir saate rezervasyon yapılamaz.");

        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync();

        // Saha satırı kilitlenir: aynı sahaya eşzamanlı kayıtlar sıraya girer, çakışma kontrolü güvenilir olur.
        var saha = (await _db.Sahalar
                .FromSqlInterpolated($"SELECT * FROM `Sahalar` WHERE `Id` = {rezervasyon.SahaId} FOR UPDATE")
                .ToListAsync())
            .FirstOrDefault(x => x.Aktif)
            ?? throw new BusinessException("Saha bulunamadı.");

        if (rezervasyon.BaslangicSaati < saha.AcilisSaati || rezervasyon.BitisSaati > saha.KapanisSaati)
            throw new BusinessException($"Saha çalışma saatleri: {saha.AcilisSaati:hh\\:mm} - {saha.KapanisSaati:hh\\:mm}");

        if (await CakismaVarMiAsync(rezervasyon.SahaId, rezervasyon.Tarih, rezervasyon.BaslangicSaati, rezervasyon.BitisSaati))
            throw new BusinessException("Seçilen saatte bu saha için çakışan rezervasyon var.");

        IFiyatlandirmaStratejisi strateji = yogunSaatFiyati
            ? new YogunSaatFiyatlandirma()
            : new StandartFiyatlandirma();

        rezervasyon.Tutar = strateji.Hesapla(saha, rezervasyon.Tarih, rezervasyon.BaslangicSaati, rezervasyon.BitisSaati);
        rezervasyon.Durum = RezervasyonDurumu.Onaylandi;

        _db.Rezervasyonlar.Add(rezervasyon);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return rezervasyon;
    }

    public async Task DurumGuncelleAsync(int id, RezervasyonDurumu durum)
    {
        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync();
        var r = await _db.Rezervasyonlar
            .Include(x => x.Satislar).ThenInclude(s => s.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Detaylar).ThenInclude(d => d.Urun)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BusinessException("Rezervasyon bulunamadı.");

        if (r.Durum == durum) return;
        if (r.Durum == RezervasyonDurumu.Iptal)
            throw new BusinessException("İptal edilmiş rezervasyonun durumu değiştirilemez. Yeni rezervasyon oluşturun.");
        if (r.Durum == RezervasyonDurumu.Tamamlandi)
            throw new BusinessException("Tamamlanmış rezervasyonun durumu değiştirilemez.");

        r.Durum = durum;
        if (durum == RezervasyonDurumu.Iptal)
            OdenmemisSiparisleriGeriAl(r);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task MusteriIptalEtAsync(int id, int musteriId)
    {
        var r = await _db.Rezervasyonlar.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.MusteriId == musteriId)
            ?? throw new BusinessException("Rezervasyon bulunamadı.");
        if (r.BaslangicDateTime <= DateTime.Now)
            throw new BusinessException("Başlamış veya geçmiş rezervasyon iptal edilemez.");
        await DurumGuncelleAsync(id, RezervasyonDurumu.Iptal);
    }

    public async Task<bool> CakismaVarMiAsync(int sahaId, DateTime tarih, TimeSpan baslangic, TimeSpan bitis, int? haricId = null)
    {
        return await _db.Rezervasyonlar.AnyAsync(x =>
            x.SahaId == sahaId &&
            x.Tarih.Date == tarih.Date &&
            x.Durum != RezervasyonDurumu.Iptal &&
            (!haricId.HasValue || x.Id != haricId.Value) &&
            baslangic < x.BitisSaati &&
            bitis > x.BaslangicSaati);
    }

    private static void OdenmemisSiparisleriGeriAl(Rezervasyon r)
    {
        foreach (var satis in r.Satislar.Where(s => s.Aktif && s.Odemeler.Count == 0))
        {
            satis.Aktif = false;
            foreach (var detay in satis.Detaylar)
                detay.Urun.StokAdedi += detay.Adet;
        }
    }
}
