using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class SatisService : ISatisService
{
    private readonly HaliSahaDbContext _db;

    public SatisService(HaliSahaDbContext db) => _db = db;

    public async Task<Satis> SatisYapAsync(int? musteriId, int? rezervasyonId, int? kullaniciId,
        List<(int UrunId, int Adet)> kalemler, OdemeTipi? odemeTipi)
    {
        if (kalemler is null || kalemler.Count == 0)
            throw new BusinessException("En az bir ürün seçilmelidir.");

        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            // Sahip kendi halı sahasında satar; müşterinin siparişi maçının halı sahasına yazılır.
            var isletmeId = _db.IsletmeId ?? await _db.Rezervasyonlar
                                .Where(x => x.Id == rezervasyonId && x.MusteriId == musteriId)
                                .Select(x => (int?)x.Saha.IsletmeId).FirstOrDefaultAsync()
                            ?? throw new BusinessException("Siparişin hangi maç için olduğunu seçin.");
            if (rezervasyonId is { } mac && !await _db.Rezervasyonlar.AnyAsync(x => x.Id == mac))
                throw new BusinessException("Rezervasyon bulunamadı.");
            var satis = new Satis
            {
                IsletmeId = isletmeId,
                MusteriId = musteriId,
                RezervasyonId = rezervasyonId,
                SatisiYapanKullaniciId = kullaniciId,
                SatisTarihi = DateTime.Now
            };

            decimal toplam = 0;
            foreach (var (urunId, adet) in kalemler.OrderBy(x => x.UrunId))
            {
                if (adet <= 0)
                    throw new BusinessException("Adet 0'dan büyük olmalıdır.");

                // Satır kilidi: eşzamanlı satışlar aynı stoğu iki kez düşemez.
                var urun = (await _db.Urunler
                        .FromSqlInterpolated($"SELECT * FROM `Urunler` WHERE `Id` = {urunId} FOR UPDATE")
                        .IgnoreQueryFilters()
                        .ToListAsync())
                    .FirstOrDefault(x => x.Aktif && x.IsletmeId == isletmeId)
                    ?? throw new BusinessException($"Ürün bulunamadı (Id={urunId}).");

                if (urun.StokAdedi < adet)
                    throw new BusinessException($"Yetersiz stok: {urun.Ad} (mevcut: {urun.StokAdedi}).");

                urun.StokAdedi -= adet;
                var detay = new SatisDetay
                {
                    UrunId = urun.Id,
                    Adet = adet,
                    BirimFiyat = urun.BirimFiyat
                };
                satis.Detaylar.Add(detay);
                toplam += detay.AraToplam;
            }

            satis.ToplamTutar = toplam;
            if (odemeTipi is { } tip)
            {
                satis.Odemeler.Add(new Odeme
                {
                    IsletmeId = isletmeId,
                    Tutar = toplam,
                    OdemeTipi = tip,
                    AlanKullaniciId = kullaniciId,
                    Aciklama = "Ürün satışı"
                });
            }

            _db.Satislar.Add(satis);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return satis;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
