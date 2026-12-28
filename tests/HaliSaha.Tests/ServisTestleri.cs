using System.Security.Cryptography;
using System.Text;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Services;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Tests;

public class ServisTestleri(VeritabaniFixture vt) : IClassFixture<VeritabaniFixture>
{
    private static readonly DateTime Gun = DateTime.Today.AddDays(30);

    private static Rezervasyon Rez(int saat, int sure = 1, int gun = 0, int sahaId = 1, int musteriId = 1) => new()
    {
        SahaId = sahaId, MusteriId = musteriId, Tarih = Gun.AddDays(gun),
        BaslangicSaati = TimeSpan.FromHours(saat), BitisSaati = TimeSpan.FromHours(saat + sure)
    };

    [Theory]
    [InlineData("0532 418 92 10")]
    [InlineData("05324189210")]
    [InlineData("5324189210")]
    [InlineData("+90 532 418 92 10")]
    public async Task Musteri_telefonu_hangi_bicimde_yazarsa_yazsin_girer(string telefon)
    {
        await using var db = vt.Yeni();
        Assert.Equal("Burak Yılmaz", (await new MusteriService(db).GirisYapAsync(telefon, "123456"))?.AdSoyad);
        Assert.Null(await new MusteriService(db).GirisYapAsync(telefon, "yanlis"));
    }

    [Fact]
    public async Task Ayni_telefon_ikinci_kez_kaydedilemez()
    {
        await using var db = vt.Yeni();
        var s = new MusteriService(db);
        await Assert.ThrowsAsync<BusinessException>(() => s.KayitOlAsync("Başka Kişi", "05324189210", "654321"));
        await Assert.ThrowsAsync<BusinessException>(() => s.EkleAsync(new Musteri { AdSoyad = "X", Telefon = "+905324189210" }));
        await Assert.ThrowsAsync<BusinessException>(() => s.EkleAsync(new Musteri { AdSoyad = "X", Telefon = "123" }));
    }

    [Fact]
    public async Task Tezgahta_kaydedilen_musteri_ayni_adla_sifre_belirler()
    {
        await using var db = vt.Yeni();
        var s = new MusteriService(db);
        var m = await s.EkleAsync(new Musteri { AdSoyad = "Tezgah Müşterisi", Telefon = "05550001122" });
        Assert.Null(await s.GirisYapAsync("05550001122", "123456"));
        await Assert.ThrowsAsync<BusinessException>(() => s.KayitOlAsync("Yabancı", "05550001122", "gizli123"));
        Assert.Equal(m.Id, (await s.KayitOlAsync("Tezgah Müşterisi", "05550001122", "gizli123")).Id);
        Assert.NotNull(await s.GirisYapAsync("0555 000 11 22", "gizli123"));
    }

    [Fact]
    public async Task Eski_sifre_kaydi_giriste_yeni_bicime_cevrilir()
    {
        await using var db = vt.Yeni();
        db.Kullanicilar.Add(new Kullanici
        {
            KullaniciAdi = "eski", AdSoyad = "Eski",
            SifreHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("parola1")))
        });
        await db.SaveChangesAsync();

        Assert.Null(await new AuthService(db).GirisYapAsync("eski", "yanlis"));
        var k = await new AuthService(db).GirisYapAsync("eski", "parola1");
        Assert.False(SifreHasher.EskiBicimMi(k!.SifreHash));
        Assert.NotNull(await new AuthService(vt.Yeni()).GirisYapAsync("eski", "parola1"));
    }

    [Fact]
    public async Task Cakisan_ve_calisma_saati_disindaki_rezervasyon_reddedilir()
    {
        await using var db = vt.Yeni();
        var s = new RezervasyonService(db);
        await s.OlusturAsync(Rez(18, 2));
        await Assert.ThrowsAsync<BusinessException>(() => s.OlusturAsync(Rez(19)));
        await Assert.ThrowsAsync<BusinessException>(() => s.OlusturAsync(Rez(23)));
        await Assert.ThrowsAsync<BusinessException>(() => s.OlusturAsync(Rez(18, gun: -60)));
        await s.OlusturAsync(Rez(20));

        var slotlar = (await new AnalizService(db, new SahteGemini()).GunlukDolulukAsync(1, Gun)).Slotlar;
        Assert.False(slotlar.Single(x => x.Baslangic.Hours == 19).Musait);
        Assert.True(slotlar.Single(x => x.Baslangic.Hours == 21).Musait);
        Assert.DoesNotContain(slotlar, x => x.Baslangic.Hours == 23);
    }

    [Fact]
    public async Task Ayni_anda_gelen_isteklerden_yalnizca_biri_rezervasyon_alir()
    {
        var sonuclar = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var db = vt.Yeni();
            try { await new RezervasyonService(db).OlusturAsync(Rez(12, gun: 1)); return true; }
            catch (BusinessException) { return false; }
        }));
        Assert.Equal(1, sonuclar.Count(x => x));
    }

    [Fact]
    public async Task Ayni_anda_satislar_stogu_asamaz()
    {
        int urunId;
        await using (var db = vt.Yeni())
            urunId = (await new UrunService(db).EkleAsync(new Urun { Ad = "Son 3", BirimFiyat = 10, StokAdedi = 3 })).Id;

        var sonuclar = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var db = vt.Yeni();
            try { await new SatisService(db).SatisYapAsync(null, null, null, [(urunId, 1)], OdemeTipi.Nakit); return true; }
            catch (BusinessException) { return false; }
        }));
        Assert.Equal(3, sonuclar.Count(x => x));
        await using var son = vt.Yeni();
        Assert.Equal(0, (await son.Urunler.FindAsync(urunId))!.StokAdedi);
    }

    [Fact]
    public async Task Portal_siparisi_kasaya_tahsil_edilince_yansir()
    {
        await using var db = vt.Yeni();
        var rezervasyon = new RezervasyonService(db);
        var kasa = new KasaService(db);
        var r = await rezervasyon.OlusturAsync(Rez(10, gun: 2));
        var once = (await kasa.GunlukOzetAsync(DateTime.Today)).ToplamTahsilat;

        var satis = await new SatisService(db).SatisYapAsync(1, r.Id, null, [(1, 2)], null);
        Assert.Equal(once, (await kasa.GunlukOzetAsync(DateTime.Today)).ToplamTahsilat);

        var borc = r.Tutar + satis.ToplamTutar;
        Assert.Equal(borc, (await rezervasyon.ListeleAsync(Gun.AddDays(2))).Single().KalanTutar);
        await Assert.ThrowsAsync<BusinessException>(() => kasa.RezervasyonOdemesiAlAsync(r.Id, borc + 1, OdemeTipi.Kart, 1));
        Assert.Equal(2, (await kasa.RezervasyonOdemesiAlAsync(r.Id, borc, OdemeTipi.Kart, 1)).Count);
        Assert.Equal(0, (await rezervasyon.ListeleAsync(Gun.AddDays(2))).Single().KalanTutar);
        Assert.Equal(once + borc, (await kasa.GunlukOzetAsync(DateTime.Today)).ToplamTahsilat);
    }

    [Fact]
    public async Task Iptal_edilen_rezervasyon_odenmemis_siparisi_geri_alir_ve_yeniden_acilamaz()
    {
        await using var db = vt.Yeni();
        var s = new RezervasyonService(db);
        var r = await s.OlusturAsync(Rez(10, gun: 3));
        var stok = (await db.Urunler.AsNoTracking().SingleAsync(x => x.Id == 2)).StokAdedi;
        await new SatisService(db).SatisYapAsync(1, r.Id, null, [(2, 4)], null);

        await Assert.ThrowsAsync<BusinessException>(() => s.MusteriIptalEtAsync(r.Id, musteriId: 2));
        await s.MusteriIptalEtAsync(r.Id, musteriId: 1);
        Assert.Equal(stok, (await db.Urunler.AsNoTracking().SingleAsync(x => x.Id == 2)).StokAdedi);
        await Assert.ThrowsAsync<BusinessException>(() => s.DurumGuncelleAsync(r.Id, RezervasyonDurumu.Tamamlandi));
        await s.OlusturAsync(Rez(10, gun: 3));
    }

    [Fact]
    public async Task Donem_ozeti_tum_gunleri_ve_hic_dolmayan_saatleri_sayar()
    {
        await using var db = vt.Yeni();
        await new RezervasyonService(db).OlusturAsync(Rez(15, 2, gun: 40, sahaId: 2));
        var o = await new AnalizService(db, new SahteGemini()).DonemOzetiAsync(Gun.AddDays(20), Gun.AddDays(45));
        var saha = o.SahaOzetleri.Single(x => x.SahaId == 2);
        Assert.Equal(26 * 14, saha.ToplamSlot);
        Assert.Equal(2, saha.DoluSlot);
        Assert.Equal(["15:00 (1 rezervasyon)", "16:00 (1 rezervasyon)"], o.EnDoluSaatler);
        Assert.Contains("09:00 (0 rezervasyon)", o.EnBosSaatler);
    }

    private sealed class SahteGemini : IGeminiAiService
    {
        public bool YapilandirilmisMi => false;
        public Task<string> AnalizUretAsync(string sistemBaglami, string kullaniciIcerigi) => Task.FromResult("");
    }
}
