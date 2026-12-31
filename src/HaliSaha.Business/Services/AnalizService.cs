using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class AnalizService : IAnalizService
{
    private readonly HaliSahaDbContext _db;

    public AnalizService(HaliSahaDbContext db) => _db = db;

    public async Task<SahaDolulukOzeti> GunlukDolulukAsync(int sahaId, DateTime tarih)
    {
        var saha = await _db.Sahalar.AsNoTracking().FirstAsync(x => x.Id == sahaId);
        var rezervasyonlar = await AktifRezervasyonlarAsync(tarih, tarih);
        return DolulukHesapla(saha, tarih, rezervasyonlar);
    }

    private Task<List<Rezervasyon>> AktifRezervasyonlarAsync(DateTime baslangic, DateTime bitis) =>
        _db.Rezervasyonlar.AsNoTracking()
            .Where(x => x.Tarih.Date >= baslangic.Date && x.Tarih.Date <= bitis.Date &&
                        x.Durum != RezervasyonDurumu.Iptal)
            .ToListAsync();

    private static SahaDolulukOzeti DolulukHesapla(Saha saha, DateTime tarih, IEnumerable<Rezervasyon> tumu)
    {
        var rezervasyonlar = tumu.Where(x => x.SahaId == saha.Id && x.Tarih.Date == tarih.Date).ToList();

        var ozet = new SahaDolulukOzeti { SahaId = saha.Id, SahaAdi = saha.Ad };

        for (var saat = saha.AcilisSaati; saat < saha.KapanisSaati; saat = saat.Add(TimeSpan.FromHours(1)))
        {
            var bitis = saat.Add(TimeSpan.FromHours(1));
            if (bitis > saha.KapanisSaati) bitis = saha.KapanisSaati;

            var slot = new SaatSlotu
            {
                Baslangic = saat,
                Bitis = bitis,
                Dolu = rezervasyonlar.Any(r => saat < r.BitisSaati && bitis > r.BaslangicSaati),
                Gecti = tarih.Date + saat <= DateTime.Now
            };

            ozet.Slotlar.Add(slot);
            ozet.ToplamSlot++;
            if (slot.Dolu) ozet.DoluSlot++;
            else ozet.BosSlot++;
        }

        return ozet;
    }

    public async Task<List<SahaDolulukOzeti>> TumSahalarGunlukAsync(DateTime tarih)
    {
        var sahalar = await _db.Sahalar.AsNoTracking().Where(x => x.Aktif).OrderBy(x => x.Ad).ToListAsync();
        var rezervasyonlar = await AktifRezervasyonlarAsync(tarih, tarih);
        return sahalar.Select(s => DolulukHesapla(s, tarih, rezervasyonlar)).ToList();
    }

    public async Task<DonemAnalizOzeti> DonemOzetiAsync(DateTime baslangic, DateTime bitis)
    {
        baslangic = baslangic.Date;
        bitis = bitis.Date;

        var rezervasyonlar = await _db.Rezervasyonlar
            .AsNoTracking()
            .Where(x => x.Tarih.Date >= baslangic && x.Tarih.Date <= bitis)
            .ToListAsync();

        var satislar = await _db.Satislar
            .AsNoTracking()
            .Include(x => x.Detaylar).ThenInclude(d => d.Urun)
            .Where(x => x.Aktif && x.SatisTarihi.Date >= baslangic && x.SatisTarihi.Date <= bitis)
            .ToListAsync();

        var aktifRez = rezervasyonlar.Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();

        var ozet = new DonemAnalizOzeti
        {
            Baslangic = baslangic,
            Bitis = bitis,
            ToplamRezervasyon = aktifRez.Count,
            IptalSayisi = rezervasyonlar.Count(x => x.Durum == RezervasyonDurumu.Iptal),
            RezervasyonGeliri = aktifRez.Sum(x => x.Tutar),
            UrunSatisGeliri = satislar.Sum(x => x.ToplamTutar)
        };

        var gunSayisi = Math.Max(1, (bitis - baslangic).Days + 1);
        var sahalar = await _db.Sahalar.AsNoTracking().Where(x => x.Aktif).OrderBy(x => x.Ad).ToListAsync();
        foreach (var saha in sahalar)
        {
            var gunlukler = Enumerable.Range(0, gunSayisi)
                .Select(i => DolulukHesapla(saha, baslangic.AddDays(i), aktifRez))
                .ToList();

            var temsil = gunlukler.First();
            temsil.ToplamSlot = gunlukler.Sum(x => x.ToplamSlot);
            temsil.DoluSlot = gunlukler.Sum(x => x.DoluSlot);
            temsil.BosSlot = gunlukler.Sum(x => x.BosSlot);
            ozet.SahaOzetleri.Add(temsil);
        }

        // Hiç rezervasyon almamış açık saatler de sayılır; yoksa en boş saatler listede görünmez.
        var saatler = ozet.SahaOzetleri
            .SelectMany(x => x.Slotlar.Select(slot => slot.Baslangic))
            .Distinct()
            .Select(saat => new
            {
                Saat = saat,
                Adet = aktifRez.Count(r => r.BaslangicSaati < saat.Add(TimeSpan.FromHours(1)) && r.BitisSaati > saat)
            })
            .ToList();

        ozet.EnBosSaatler = saatler
            .OrderBy(x => x.Adet).ThenBy(x => x.Saat).Take(3)
            .Select(x => $"{x.Saat:hh\\:mm} ({x.Adet} rezervasyon)").ToList();

        ozet.CokSatanUrunler = satislar
            .SelectMany(x => x.Detaylar)
            .GroupBy(x => x.Urun.Ad)
            .Select(g => new UrunSatisOzeti
            {
                UrunAdi = g.Key,
                Adet = g.Sum(x => x.Adet),
                Ciro = g.Sum(x => x.Adet * x.BirimFiyat)
            })
            .OrderByDescending(x => x.Adet)
            .Take(5)
            .ToList();

        ozet.KritikStokUrunleri = await _db.Urunler
            .Where(x => x.Aktif && x.StokAdedi <= x.KritikStok)
            .Select(x => $"{x.Ad} (stok: {x.StokAdedi})")
            .ToListAsync();

        return ozet;
    }
}
