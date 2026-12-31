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

    public Task<List<Rezervasyon>> ListeleAsync(DateTime tarih) => AralikListeleAsync(tarih, tarih);

    public Task<List<Rezervasyon>> AralikListeleAsync(DateTime baslangic, DateTime bitis) =>
        Sirali(Detayli().Where(x => x.Tarih.Date >= baslangic.Date && x.Tarih.Date <= bitis.Date));

    private static Task<List<Rezervasyon>> Sirali(IQueryable<Rezervasyon> q) =>
        q.OrderBy(x => x.Tarih).ThenBy(x => x.BaslangicSaati).ThenBy(x => x.Id).ToListAsync();

    private IQueryable<Rezervasyon> Detayli() =>
        _db.Rezervasyonlar
            .AsNoTracking()
            .Include(x => x.Saha)
            .Include(x => x.Musteri)
            .Include(x => x.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Odemeler)
            .AsSplitQuery();

    public Task<List<Rezervasyon>> MusteriyeGoreListeleAsync(int musteriId) =>
        _db.Rezervasyonlar
            .AsNoTracking()
            .Include(x => x.Saha).ThenInclude(s => s.Isletme)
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

    public async Task<Rezervasyon> OlusturAsync(Rezervasyon rezervasyon)
    {
        if (rezervasyon.BitisSaati <= rezervasyon.BaslangicSaati)
            throw new BusinessException("Bitiş saati başlangıçtan sonra olmalıdır.");

        // Halı saha sahibi, başlamış ama bitmemiş saate kayıt açabilir (kapıdan gelen müşteri). Portal açamaz.
        var portal = rezervasyon.OlusturanKullaniciId is null;
        var sinir = portal ? rezervasyon.BaslangicDateTime : rezervasyon.BitisDateTime;
        if (sinir <= DateTime.Now)
            throw new BusinessException("Geçmiş bir saate rezervasyon yapılamaz.");

        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync();

        // Saha satırı kilitlenir: aynı sahaya eşzamanlı kayıtlar sıraya girer, çakışma kontrolü güvenilir olur.
        var saha = (await _db.Sahalar
                .FromSqlInterpolated($"SELECT * FROM `Sahalar` WHERE `Id` = {rezervasyon.SahaId} FOR UPDATE")
                .IgnoreQueryFilters() // Süzgeç sorguyu sarmalar, satır kilidini bozar; işletme aşağıda denetlenir
                .ToListAsync())
            .FirstOrDefault(x => x.Aktif && (_db.IsletmeId is null || x.IsletmeId == _db.IsletmeId))
            ?? throw new BusinessException("Saha bulunamadı.");
        var isletme = await _db.Isletmeler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == saha.IsletmeId && x.Aktif)
            ?? throw new BusinessException("Bu halı saha şu anda rezervasyon almıyor.");

        if (rezervasyon.BaslangicSaati < saha.AcilisSaati || rezervasyon.BitisSaati > saha.KapanisSaati)
            throw new BusinessException($"Saha çalışma saatleri: {saha.AcilisSaati:hh\\:mm} - {saha.KapanisSaati:hh\\:mm}");

        if (await CakismaVarMiAsync(rezervasyon))
            throw new BusinessException("Bu saha seçilen saatte dolu. Başka bir saat seçin.");

        IFiyatlandirmaStratejisi strateji = Fiyatlandirma.Icin(isletme);
        rezervasyon.Tutar = strateji.Hesapla(saha, rezervasyon.Tarih, rezervasyon.BaslangicSaati, rezervasyon.BitisSaati);
        rezervasyon.Durum = RezervasyonDurumu.Onaylandi;

        _db.Rezervasyonlar.Add(rezervasyon);
        await _db.SaveChangesAsync();
        // Müşteri bu halı sahada ilk kez oynuyorsa sahibinin müşteri listesine girer.
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT IGNORE INTO `IsletmeMusterileri` (`IsletmeId`, `MusteriId`) VALUES ({saha.IsletmeId}, {rezervasyon.MusteriId})");
        await tx.CommitAsync();
        return rezervasyon;
    }

    public async Task IptalEtAsync(int id)
    {
        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync();
        var r = await _db.Rezervasyonlar
            .Include(x => x.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Odemeler)
            .Include(x => x.Satislar).ThenInclude(s => s.Detaylar).ThenInclude(d => d.Urun)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BusinessException("Rezervasyon bulunamadı.");

        if (r.Durum == RezervasyonDurumu.Iptal) return;
        // Ödenmemiş geçmiş maç iptal edilebilir: müşteri gelmemiş olabilir.
        if (r.Oynandi && r.KalanTutar <= 0)
            throw new BusinessException("Oynanmış ve ödemesi alınmış maç iptal edilemez.");

        r.Durum = RezervasyonDurumu.Iptal;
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
        await IptalEtAsync(id);
    }

    private Task<bool> CakismaVarMiAsync(Rezervasyon yeni) =>
        _db.Rezervasyonlar.AnyAsync(x =>
            x.SahaId == yeni.SahaId &&
            x.Tarih.Date == yeni.Tarih.Date &&
            x.Durum != RezervasyonDurumu.Iptal &&
            yeni.BaslangicSaati < x.BitisSaati &&
            yeni.BitisSaati > x.BaslangicSaati);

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
