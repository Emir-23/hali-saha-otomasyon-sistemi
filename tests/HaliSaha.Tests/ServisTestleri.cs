using System.Security.Cryptography;
using System.Text;
using HaliSaha.Business;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Business.Pricing;
using HaliSaha.Business.Services;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.Data.Security;
using HaliSaha.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HaliSaha.Tests;

public class ServisTestleri(VeritabaniFixture vt) : IClassFixture<VeritabaniFixture>
{
    private static readonly DateTime Gun = DateTime.Today.AddDays(30);

    /// <summary>Bugün alınan ödemelerin toplamı; giderler sayılmaz.</summary>
    private static async Task<decimal> BugunGiren(KasaService kasa) =>
        (await kasa.ListeleAsync(DateTime.Today, DateTime.Today)).Where(x => x.Tutar > 0).Sum(x => x.Tutar);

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
        Assert.Equal("Burak Yılmaz", (await s.ArayanMusteriAsync("X", "+905324189210")).AdSoyad);
        await Assert.ThrowsAsync<BusinessException>(() => s.ArayanMusteriAsync("X", "123"));
        await Assert.ThrowsAsync<BusinessException>(() => s.ArayanMusteriAsync(" ", "05550001199"));
    }

    [Fact]
    public async Task Telefonla_yer_ayirtan_musteri_ayni_adla_sifre_belirler()
    {
        await using var db = vt.Yeni();
        var s = new MusteriService(db);
        var m = await s.ArayanMusteriAsync("Arayan Müşteri", "05550001122");
        Assert.Null(await s.GirisYapAsync("05550001122", "123456"));
        await Assert.ThrowsAsync<BusinessException>(() => s.KayitOlAsync("Yabancı", "05550001122", "gizli123"));
        Assert.Equal(m.Id, (await s.KayitOlAsync("Arayan Müşteri", "05550001122", "gizli123")).Id);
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

        var slotlar = (await new AnalizService(db).GunlukDolulukAsync(1, Gun)).Slotlar;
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
        var once = await BugunGiren(kasa);

        var satis = await new SatisService(db).SatisYapAsync(1, r.Id, null, [(1, 2)], null);
        Assert.Equal(once, await BugunGiren(kasa));

        var borc = r.Tutar + satis.ToplamTutar;
        Assert.Equal(borc, (await rezervasyon.ListeleAsync(Gun.AddDays(2))).Single().KalanTutar);
        await Assert.ThrowsAsync<BusinessException>(() => kasa.RezervasyonOdemesiAlAsync(r.Id, borc + 1, OdemeTipi.Kart, 1));
        Assert.Equal(2, (await kasa.RezervasyonOdemesiAlAsync(r.Id, borc, OdemeTipi.Kart, 1)).Count);
        Assert.Equal(0, (await rezervasyon.ListeleAsync(Gun.AddDays(2))).Single().KalanTutar);
        Assert.Equal(once + borc, await BugunGiren(kasa));
    }

    [Fact]
    public async Task Iptal_edilen_rezervasyon_odenmemis_siparisi_geri_alir_ve_saati_bosaltir()
    {
        await using var db = vt.Yeni();
        var s = new RezervasyonService(db);
        var r = await s.OlusturAsync(Rez(10, gun: 3));
        var stok = (await db.Urunler.AsNoTracking().SingleAsync(x => x.Id == 2)).StokAdedi;
        await new SatisService(db).SatisYapAsync(1, r.Id, null, [(2, 4)], null);

        await Assert.ThrowsAsync<BusinessException>(() => s.MusteriIptalEtAsync(r.Id, musteriId: 2));
        await s.MusteriIptalEtAsync(r.Id, musteriId: 1);
        Assert.Equal(stok, (await db.Urunler.AsNoTracking().SingleAsync(x => x.Id == 2)).StokAdedi);
        await s.OlusturAsync(Rez(10, gun: 3));
    }

    [Fact]
    public async Task Saati_gecen_mac_oynanmis_sayilir_ve_odenmisse_iptal_edilemez()
    {
        await using var db = vt.Yeni();
        Rezervasyon Dunku(int saat)
        {
            var r = Rez(saat, gun: -31);
            (r.Tutar, r.Durum) = (1000, RezervasyonDurumu.Onaylandi);
            return r;
        }
        var (gelmedi, odendi) = (Dunku(9), Dunku(10));
        db.Rezervasyonlar.AddRange(gelmedi, odendi);
        await db.SaveChangesAsync();
        await new KasaService(db).RezervasyonOdemesiAlAsync(odendi.Id, 1000, OdemeTipi.Nakit, null);

        var s = new RezervasyonService(db);
        await Assert.ThrowsAsync<BusinessException>(() => s.IptalEtAsync(odendi.Id));
        await s.IptalEtAsync(gelmedi.Id);

        var dun = await s.ListeleAsync(Gun.AddDays(-31));
        Assert.True(dun.Single(x => x.Id == odendi.Id).Oynandi);
        Assert.False(dun.Single(x => x.Id == gelmedi.Id).Oynandi);
        Assert.False((await s.OlusturAsync(Rez(9, gun: 9))).Oynandi);
    }

    [Theory]
    [InlineData(DayOfWeek.Wednesday, 10, 2, 2000, "")]
    [InlineData(DayOfWeek.Wednesday, 17, 2, 2100, "18:00 sonrası +%10")]
    [InlineData(DayOfWeek.Wednesday, 18, 1, 1100, "18:00 sonrası +%10")]
    [InlineData(DayOfWeek.Saturday, 10, 2, 2300, "hafta sonu +%15")]
    [InlineData(DayOfWeek.Sunday, 17, 2, 2400, "hafta sonu +%15, 18:00 sonrası +%10")]
    public void Yogun_saat_zammi_yalnizca_gecerli_saatlere_eklenir(DayOfWeek gun, int bas, int sure, int beklenen, string aciklama)
    {
        var saha = new Saha { SaatlikUcret = 1000 };
        var tarih = Enumerable.Range(0, 7).Select(x => Gun.AddDays(x)).First(x => x.DayOfWeek == gun);
        var (b, s) = (TimeSpan.FromHours(bas), TimeSpan.FromHours(bas + sure));

        var acik = Fiyatlandirma.Icin(new Isletme());
        Assert.Equal((beklenen, aciklama), (acik.Hesapla(saha, tarih, b, s), acik.ZamAciklamasi(tarih, b, s)));
        var kapali = Fiyatlandirma.Icin(new Isletme { YogunSaatZammi = false });
        Assert.Equal((1000m * sure, ""), (kapali.Hesapla(saha, tarih, b, s), kapali.ZamAciklamasi(tarih, b, s)));
    }

    [Fact]
    public async Task Yogun_saat_zammi_sahibe_ve_musteriye_ayni_uygulanir_ve_ayarla_kapanir()
    {
        await using var sahip = vt.Yeni();
        await using var portal = vt.Yeni(isletmeId: null);
        var carsamba = Enumerable.Range(60, 7).First(x => Gun.AddDays(x).DayOfWeek == DayOfWeek.Wednesday);
        var ucret = (await new SahaService(sahip).GetirAsync(1))!.SaatlikUcret;
        var ayarlar = new IsletmeService(vt.Yeni());

        async Task ZamAsync(bool acik)
        {
            var isletme = (await ayarlar.GetirAsync(1))!;
            isletme.YogunSaatZammi = acik;
            await ayarlar.GuncelleAsync(isletme);
        }

        Assert.Equal(ucret * 1.10m, (await new RezervasyonService(sahip).OlusturAsync(Rez(19, gun: carsamba))).Tutar);
        Assert.Equal(ucret * 1.10m, (await new RezervasyonService(portal).OlusturAsync(Rez(20, gun: carsamba))).Tutar);
        await ZamAsync(false);
        try
        {
            Assert.Equal(ucret, (await new RezervasyonService(portal).OlusturAsync(Rez(21, gun: carsamba))).Tutar);
        }
        finally
        {
            await ZamAsync(true);
        }
    }

    [Fact]
    public async Task Donem_ozeti_tum_gunleri_ve_hic_dolmayan_saatleri_sayar()
    {
        await using var db = vt.Yeni();
        await new RezervasyonService(db).OlusturAsync(Rez(15, 2, gun: 40, sahaId: 2));
        var o = await new AnalizService(db).DonemOzetiAsync(Gun.AddDays(20), Gun.AddDays(45));
        var saha = o.SahaOzetleri.Single(x => x.SahaId == 2);
        Assert.Equal(26 * 14, saha.ToplamSlot);
        Assert.Equal(2, saha.DoluSlot);
        Assert.Contains("09:00 (0 rezervasyon)", o.EnBosSaatler);
    }

    [Fact]
    public async Task Reddedilen_musteri_duzenlemesi_sonradan_kaydedilmez()
    {
        await using var db = vt.Yeni();
        var s = new MusteriService(db);
        var m = await s.ArayanMusteriAsync("Düzenlenen", "05550003344");
        await new RezervasyonService(db).OlusturAsync(Rez(10, gun: 9, musteriId: m.Id));
        var kayit = (await s.GetirAsync(m.Id))!;
        kayit.Telefon = "05324189210";
        await Assert.ThrowsAsync<BusinessException>(() => s.GuncelleAsync(kayit));
        await s.ArayanMusteriAsync("Sonraki", "05550005566");
        Assert.Equal("0555 000 33 44", (await vt.Yeni().Musteriler.FindAsync(m.Id))!.Telefon);
    }

    [Fact]
    public async Task Sahip_kendi_hesabi_olan_musterinin_bilgisini_degistiremez()
    {
        await using var db = vt.Yeni();
        var s = new MusteriService(db);
        var m = (await s.ListeleAsync()).First(x => x.SifreHash is not null);
        var kayit = (await s.GetirAsync(m.Id))!;
        kayit.AdSoyad = "Sahibin Yazdığı";
        await Assert.ThrowsAsync<BusinessException>(() => s.GuncelleAsync(kayit));
        await s.NotKaydetAsync(m.Id, "Sahibin notu");
        Assert.Equal(m.AdSoyad, (await vt.Yeni().Musteriler.FindAsync(m.Id))!.AdSoyad);
    }

    [Fact]
    public async Task Yaklasan_rezervasyonu_olan_musteri_silinemez()
    {
        await using var db = vt.Yeni();
        var s = new MusteriService(db);
        var m = await s.ArayanMusteriAsync("Silinecek", "05550007788");
        var r = await new RezervasyonService(db).OlusturAsync(Rez(11, gun: 5, musteriId: m.Id));
        await Assert.ThrowsAsync<BusinessException>(() => s.ListedenCikarAsync(m.Id));
        await new RezervasyonService(db).MusteriIptalEtAsync(r.Id, m.Id);
        await s.ListedenCikarAsync(m.Id);
        Assert.DoesNotContain(await s.ListeleAsync(), x => x.Id == m.Id);
        Assert.Single(await new RezervasyonService(db).AralikListeleAsync(Gun.AddDays(5), Gun.AddDays(5)));
    }

    [Fact]
    public async Task Telefon_benzersizligini_veritabani_da_korur()
    {
        await using var db = vt.Yeni();
        var ilk = new Musteri { AdSoyad = "Birinci", Telefon = "0555 000 99 11" };
        db.Musteriler.Add(ilk);
        await db.SaveChangesAsync();

        await using var db2 = vt.Yeni();
        db2.Musteriler.Add(new Musteri { AdSoyad = "İkinci", Telefon = "05550009911" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());

        // Silinen müşterinin numarası yeniden kullanılabilir.
        await new MusteriService(vt.Yeni(isletmeId: null)).HesapDurumuAsync(ilk.Id, aktif: false);
        await using var db3 = vt.Yeni();
        Assert.True((await new MusteriService(db3).ArayanMusteriAsync("Yeni", "05550009911")).Id > 0);
    }

    [Fact]
    public async Task Eski_veritabani_veri_kaybetmeden_devralinir()
    {
        await using var db = vt.Yeni(isletmeId: null, "halisaha_eski_test");
        await db.Database.EnsureDeletedAsync();
        try
        {
            // Migration öncesi hâl: geçmiş tablosu ve sonradan eklenen kolon yok.
            await db.GetService<IMigrator>().MigrateAsync(db.Database.GetMigrations().First());
            await db.Database.ExecuteSqlRawAsync("DROP TABLE `__EFMigrationsHistory`");
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE `Musteriler` DROP COLUMN `TakimAdi`");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO `Musteriler` (`AdSoyad`,`Telefon`,`SmsHatirlatma`,`BosSahaBildirim`,`OlusturmaTarihi`,`Aktif`) " +
                "VALUES ('Eski Kayıt','0555 123 45 67',1,1,NOW(),1),('Aynı Numara','05551234567',1,1,NOW(),1)");

            // Yinelenen numara varken anlaşılır hata verir, düzeltilince devam eder.
            await Assert.ThrowsAsync<InvalidOperationException>(() => DbSeeder.SeedAsync(db));
            await db.Database.ExecuteSqlRawAsync("UPDATE `Musteriler` SET `Aktif`=0 WHERE `AdSoyad`='Aynı Numara'");
            await DbSeeder.SeedAsync(db);
            await DbSeeder.SeedAsync(db);

            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Equal(2, await db.Musteriler.CountAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task Tek_isletmeli_veritabani_kayipsiz_uc_role_tasinir()
    {
        await using var db = vt.Yeni(isletmeId: null, "halisaha_tasima_test");
        await db.Database.EnsureDeletedAsync();
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("AktifTelefonBenzersiz");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO `Kullanicilar` (`Id`,`KullaniciAdi`,`SifreHash`,`AdSoyad`,`Rol`,`OlusturmaTarihi`,`Aktif`) VALUES (1,'admin','x','Sistem',1,NOW(),1),(2,'gorevli','x','Görevli',2,NOW(),1);
                INSERT INTO `Sahalar` (`Id`,`Ad`,`SaatlikUcret`,`AcilisSaati`,`KapanisSaati`,`OlusturmaTarihi`,`Aktif`) VALUES (1,'Saha',1000,'09:00','23:00',NOW(),1);
                INSERT INTO `Musteriler` (`Id`,`AdSoyad`,`Telefon`,`Notlar`,`SmsHatirlatma`,`BosSahaBildirim`,`OlusturmaTarihi`,`Aktif`) VALUES (1,'Notlu Müşteri','0555 111 11 11','Salı gelir',1,1,NOW(),1);
                INSERT INTO `Odemeler` (`OdemeTarihi`,`Tutar`,`OdemeTipi`,`AlanKullaniciId`,`OlusturmaTarihi`,`Aktif`) VALUES (NOW(),250,1,2,NOW(),1);
                INSERT INTO `Rezervasyonlar` (`SahaId`,`MusteriId`,`Tarih`,`BaslangicSaati`,`BitisSaati`,`Durum`,`Tutar`,`OlusturmaTarihi`,`Aktif`) VALUES (1,1,'2026-01-05','19:00','20:00',3,1000,NOW(),1),(1,1,'2026-01-05','20:00','21:00',2,1000,NOW(),1);
                """);
            await DbSeeder.SeedAsync(db);
            await DbSeeder.SeedAsync(db);

            var isletme = await db.Isletmeler.SingleAsync();
            Assert.True(isletme.YogunSaatZammi);
            var maclar = await db.Rezervasyonlar.OrderBy(x => x.BaslangicSaati).ToListAsync();
            Assert.Equal([RezervasyonDurumu.Onaylandi, RezervasyonDurumu.Iptal], maclar.Select(x => x.Durum));
            Assert.True(maclar[0].Oynandi);
            Assert.Equal(isletme.Id, (await db.Sahalar.SingleAsync()).IsletmeId);
            Assert.Equal((250m, isletme.Id, 2), await db.Odemeler.Select(x => new ValueTuple<decimal, int, int?>(x.Tutar, x.IsletmeId, x.AlanKullaniciId)).SingleAsync());
            Assert.Equal("Salı gelir", (await db.IsletmeMusterileri.SingleAsync()).Notlar);
            Assert.False((await db.Kullanicilar.SingleAsync(x => x.KullaniciAdi == "gorevli")).Aktif);
            Assert.Equal(KullaniciRol.SuperAdmin, (await db.Kullanicilar.SingleAsync(x => x.KullaniciAdi == "admin")).Rol);
            Assert.Equal(isletme.Id, (await new AuthService(db).GirisYapAsync("sahip", "sahip123"))!.IsletmeId);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task Sahip_baska_hali_sahanin_kaydini_goremez_ve_degistiremez()
    {
        await using var bir = vt.Yeni(1);
        await using var iki = vt.Yeni(2);
        var urun = await new UrunService(iki).EkleAsync(new Urun { Ad = "Yalnız ikincide", BirimFiyat = 5, StokAdedi = 9 });
        var saha = (await new SahaService(iki).ListeleAsync()).First();
        var musteri = await new MusteriService(iki).ArayanMusteriAsync("İkinci Sahanın Müşterisi", "05557770001");
        var rez = await new RezervasyonService(iki).OlusturAsync(Rez(13, gun: 7, sahaId: saha.Id, musteriId: musteri.Id));
        await new KasaService(iki).RezervasyonOdemesiAlAsync(rez.Id, 100, OdemeTipi.Nakit, null);
        await new KasaService(iki).ManuelHareketKaydetAsync(40, OdemeTipi.Nakit, "Yalnız ikincinin geliri", null);

        Assert.Equal(2, urun.IsletmeId);
        Assert.DoesNotContain(await new UrunService(bir).ListeleAsync(), x => x.Id == urun.Id);
        Assert.All(await new SahaService(bir).ListeleAsync(false), x => Assert.Equal(1, x.IsletmeId));
        Assert.DoesNotContain(await new MusteriService(bir).ListeleAsync(), x => x.Id == musteri.Id);
        Assert.Empty(await new RezervasyonService(bir).ListeleAsync(Gun.AddDays(7)));
        Assert.All(await new KasaService(bir).ListeleAsync(), x => Assert.Equal(1, x.IsletmeId));
        Assert.DoesNotContain((await new AnalizService(bir).DonemOzetiAsync(Gun, Gun)).SahaOzetleri, x => x.SahaId == saha.Id);

        await Assert.ThrowsAsync<BusinessException>(() => new RezervasyonService(bir).IptalEtAsync(rez.Id));
        await Assert.ThrowsAsync<BusinessException>(() => new RezervasyonService(bir).OlusturAsync(Rez(15, gun: 7, sahaId: saha.Id)));
        await Assert.ThrowsAsync<BusinessException>(() => new KasaService(bir).RezervasyonOdemesiAlAsync(rez.Id, 100, OdemeTipi.Nakit, null));
        await Assert.ThrowsAsync<BusinessException>(() => new SatisService(bir).SatisYapAsync(null, null, null, [(urun.Id, 1)], OdemeTipi.Nakit));
        saha.Ad = "Ele geçirildi";
        await Assert.ThrowsAsync<InvalidOperationException>(() => new SahaService(bir).GuncelleAsync(saha));
        await Assert.ThrowsAsync<BusinessException>(() => new IsletmeService(bir).OzetlerAsync(Gun, Gun));
        await Assert.ThrowsAsync<BusinessException>(() => new MusteriService(bir).HesaplarAsync());
    }

    [Fact]
    public async Task Ayni_musteri_iki_hali_sahada_tek_hesapla_ve_ayri_notla_durur()
    {
        await using var bir = vt.Yeni(1);
        await using var iki = vt.Yeni(2);
        var (s1, s2) = (new MusteriService(bir), new MusteriService(iki));
        var m = await s1.ArayanMusteriAsync("Ortak Müşteri", "05557770002");
        Assert.DoesNotContain(await s1.ListeleAsync(), x => x.Id == m.Id); // Listeye ilk rezervasyonuyla girer
        var ilkRez = await new RezervasyonService(bir).OlusturAsync(Rez(10, gun: 10, musteriId: m.Id));
        await s1.NotKaydetAsync(m.Id, "Birincinin notu");
        Assert.Equal(m.Id, (await s2.ArayanMusteriAsync("Ortak M.", "+905557770002")).Id);
        var ikinciSaha = (await new SahaService(iki).ListeleAsync()).First();
        await new RezervasyonService(iki).OlusturAsync(Rez(12, gun: 10, sahaId: ikinciSaha.Id, musteriId: m.Id));
        await s2.NotKaydetAsync(m.Id, "İkincinin notu");

        async Task<string?> Not(int isletmeId) =>
            (await new MusteriService(vt.Yeni(isletmeId)).ListeleAsync()).Single(x => x.Id == m.Id).Isletmeler.Single().Notlar;
        Assert.Equal("Birincinin notu", await Not(1));
        Assert.Equal("İkincinin notu", await Not(2));

        // Bir halı saha listesinden çıkarınca hesap ve diğer halı sahadaki kaydı durur.
        await new RezervasyonService(bir).IptalEtAsync(ilkRez.Id);
        await s1.ListedenCikarAsync(m.Id);
        Assert.DoesNotContain(await s1.ListeleAsync(), x => x.Id == m.Id);
        Assert.Equal("İkincinin notu", await Not(2));
    }

    [Fact]
    public async Task Musteri_baska_hali_sahada_oynayinca_listeye_girer_ve_yalniz_oranin_urununu_alir()
    {
        await using var portal = vt.Yeni(isletmeId: null);
        var saha = (await new SahaService(portal).ListeleAsync(isletmeId: 2)).First();
        var urun = (await new UrunService(portal).ListeleAsync(isletmeId: 2)).First();
        var musteri = await new MusteriService(portal).KayitOlAsync("Yeni Oyuncu", "05557770003", "gizli123");
        Assert.DoesNotContain(await new MusteriService(vt.Yeni(2)).ListeleAsync(), x => x.Id == musteri.Id);

        var rez = await new RezervasyonService(portal).OlusturAsync(Rez(16, gun: 8, sahaId: saha.Id, musteriId: musteri.Id));
        await new RezervasyonService(portal).OlusturAsync(Rez(18, gun: 8, sahaId: saha.Id, musteriId: musteri.Id));
        Assert.Contains(await new MusteriService(vt.Yeni(2)).ListeleAsync(), x => x.Id == musteri.Id);
        Assert.DoesNotContain(await new MusteriService(vt.Yeni(1)).ListeleAsync(), x => x.Id == musteri.Id);

        var satis = new SatisService(portal);
        Assert.Equal(2, (await satis.SatisYapAsync(musteri.Id, rez.Id, null, [(urun.Id, 1)], null)).IsletmeId);
        await Assert.ThrowsAsync<BusinessException>(() => satis.SatisYapAsync(musteri.Id, rez.Id, null, [(1, 1)], null));
        await Assert.ThrowsAsync<BusinessException>(() => satis.SatisYapAsync(musteri.Id, null, null, [(urun.Id, 1)], null));

        // Kendi hesabına bu numarayla giren müşterinin telefonunu halı saha değiştiremez.
        var sahip = new MusteriService(vt.Yeni(2));
        var kayit = (await sahip.GetirAsync(musteri.Id))!;
        kayit.Telefon = "05557770009";
        await Assert.ThrowsAsync<BusinessException>(() => sahip.GuncelleAsync(kayit));
    }

    [Fact]
    public async Task Super_admin_hali_saha_ve_sahip_ekler_kapatinca_giris_ve_rezervasyon_durur()
    {
        await using var db = vt.Yeni(isletmeId: null);
        var s = new IsletmeService(db);
        IsletmeBilgisi Bilgi(string kullaniciAdi, string? sifre, int? id = null) => new()
            { IsletmeId = id, Ad = "Deneme Sahası", SahipAdSoyad = "Deneme Sahibi", KullaniciAdi = kullaniciAdi, Sifre = sifre };
        await Assert.ThrowsAsync<BusinessException>(() => s.KaydetAsync(Bilgi("deneme", "kisa")));
        await Assert.ThrowsAsync<BusinessException>(() => s.KaydetAsync(Bilgi("ADMIN", "gizli123")));
        var isletme = await s.KaydetAsync(Bilgi("deneme", "gizli123"));
        var saha = await new SahaService(vt.Yeni(isletme.Id)).EkleAsync(new Saha { Ad = "Tek Saha", SaatlikUcret = 900 });

        async Task<Kullanici?> Giris(string sifre) => await new AuthService(vt.Yeni(isletmeId: null)).GirisYapAsync("deneme", sifre);
        var sahip = await Giris("gizli123");
        Assert.Equal((isletme.Id, KullaniciRol.HaliSahaSahibi), (sahip!.IsletmeId!.Value, sahip.Rol));

        // Şifre boşsa değişmez, doluysa değişir; sahip kendisi de değiştirebilir.
        await s.KaydetAsync(Bilgi("deneme", "", isletme.Id));
        Assert.NotNull(await Giris("gizli123"));
        await s.KaydetAsync(Bilgi("deneme", "yeni1234", isletme.Id));
        Assert.Null(await Giris("gizli123"));
        await Assert.ThrowsAsync<BusinessException>(() => new AuthService(vt.Yeni(isletme.Id)).SifreDegistirAsync(sahip.Id, "yanlis", "baska123"));
        await new AuthService(vt.Yeni(isletme.Id)).SifreDegistirAsync(sahip.Id, "yeni1234", "baska123");
        Assert.NotNull(await Giris("baska123"));

        await new RezervasyonService(vt.Yeni(isletme.Id)).OlusturAsync(Rez(20, gun: 9, sahaId: saha.Id));
        var ozet = (await s.OzetlerAsync(Gun.AddDays(9), Gun.AddDays(9))).Single(x => x.IsletmeId == isletme.Id);
        Assert.Equal((1, 1, 1, "deneme"), (ozet.SahaSayisi, ozet.DonemMac, ozet.YaklasanMac, ozet.KullaniciAdi));

        await s.DurumDegistirAsync(isletme.Id, aktif: false);
        await Assert.ThrowsAsync<BusinessException>(() => Giris("baska123"));
        Assert.DoesNotContain(await s.ListeleAsync(), x => x.Id == isletme.Id);
        Assert.DoesNotContain(await new SahaService(vt.Yeni(isletmeId: null)).ListeleAsync(), x => x.Id == saha.Id);
        await Assert.ThrowsAsync<BusinessException>(() => new RezervasyonService(vt.Yeni(isletmeId: null)).OlusturAsync(Rez(21, gun: 9, sahaId: saha.Id)));
        await s.DurumDegistirAsync(isletme.Id, aktif: true);
        Assert.NotNull(await Giris("baska123"));
    }

    [Fact]
    public async Task Super_adminin_gunluk_odeme_ve_mac_listeleri_ozet_toplamlariyla_aynidir()
    {
        // Bir maç birinci, bir maç ikinci halı sahada.
        var ikinciSaha = (await new SahaService(vt.Yeni(isletmeId: 2)).ListeleAsync()).First();
        await new RezervasyonService(vt.Yeni(isletmeId: 1)).OlusturAsync(Rez(20, gun: 11));
        await new RezervasyonService(vt.Yeni(isletmeId: 2)).OlusturAsync(Rez(20, gun: 11, sahaId: ikinciSaha.Id));
        await using var db = vt.Yeni(isletmeId: null);
        var bugun = DateTime.Today;

        var ozetler = await new IsletmeService(db).OzetlerAsync(bugun.AddDays(-29), bugun);
        var odemeler = await new KasaService(db).ListeleAsync(bugun.AddDays(-29), bugun);
        Assert.Equal(ozetler.Sum(x => x.DonemOdeme), odemeler.Where(x => x.Tutar > 0).Sum(x => x.Tutar));

        var gun = Gun.AddDays(11);
        var maclar = (await new RezervasyonService(db).ListeleAsync(gun)).Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        Assert.Equal([1, 2], maclar.Select(x => x.Saha.IsletmeId).Order()); // Süzgeç süper adminde bütün halı sahaları gösterir
        Assert.Equal((await new IsletmeService(db).OzetlerAsync(gun, gun)).Sum(x => x.DonemMac), maclar.Count);
    }

    [Fact]
    public async Task Super_admin_musteri_hesabini_kapatir_ve_sifresini_yeniler()
    {
        await using var db = vt.Yeni(isletmeId: null);
        var s = new MusteriService(db);
        var m = await s.KayitOlAsync("Hesap Denemesi", "05557770004", "eski1234");
        await s.SifreBelirleAsync(m.Id, "yeni1234");
        Assert.Null(await s.GirisYapAsync("05557770004", "eski1234"));
        Assert.NotNull(await s.GirisYapAsync("05557770004", "yeni1234"));
        await s.HesapDurumuAsync(m.Id, aktif: false);
        Assert.Null(await s.GirisYapAsync("05557770004", "yeni1234"));
        Assert.False((await s.HesaplarAsync()).Single(x => x.Id == m.Id).Aktif);

        // Numara bu arada yeni bir hesaba verildiyse eski hesap açılamaz.
        await s.KayitOlAsync("Yeni Hesap", "05557770004", "yeni1234");
        await Assert.ThrowsAsync<BusinessException>(() => s.HesapDurumuAsync(m.Id, aktif: true));
    }

    [Fact]
    public async Task Gemini_istegi_ve_hatalari_dogru_islenir()
    {
        HttpRequestMessage? giden = null;
        GeminiAiService Servis(int kod, string govde) => new(
            new HttpClient(new SahteHttp(m => { giden = m; return new((System.Net.HttpStatusCode)kod) { Content = new StringContent(govde) }; })),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Gemini:ApiKey"] = "test-anahtari" }).Build());

        var yanit = """{"candidates":[{"content":{"parts":[{"text":"gizli","thought":true},{"text":"- Öneri"}]}}]}""";
        Assert.Equal("- Öneri", await Servis(200, yanit).YanitUretAsync("s", [new(true, "k")]));
        Assert.DoesNotContain("test-anahtari", giden!.RequestUri!.ToString());
        Assert.Equal("test-anahtari", giden.Headers.GetValues("x-goog-api-key").Single());

        foreach (var (kod, beklenen) in new[] { (400, "geçersiz"), (404, "bulunamadı"), (429, "sınırı"), (503, "yoğun") })
        {
            var hata = await Assert.ThrowsAsync<BusinessException>(() => Servis(kod, "API_KEY_INVALID").YanitUretAsync("s", [new(true, "k")]));
            Assert.Contains(beklenen, hata.Message);
        }

        var aski = await Assert.ThrowsAsync<BusinessException>(() => Servis(403, "CONSUMER_SUSPENDED").YanitUretAsync("s", [new(true, "k")]));
        Assert.Contains("askıya", aski.Message);
    }

    [Fact]
    public async Task Gemini_yogunsa_kendiliginden_yeniden_denenir()
    {
        var istekSayisi = 0;
        var http = new HttpClient(new SahteHttp(_ => ++istekSayisi == 1
            ? new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable) { Content = new StringContent("") }
            : new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("""{"candidates":[{"content":{"parts":[{"text":"Öneri"}]}}]}""")
            }));
        var ayar = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Gemini:ApiKey"] = "test-anahtari" }).Build();

        Assert.Equal("Öneri", await new GeminiAiService(http, ayar).YanitUretAsync("s", [new(true, "k")]));
        Assert.Equal(2, istekSayisi);
    }

    [Fact]
    public async Task Sohbet_yalnizca_kendi_hali_sahasinin_verisini_gonderir_ve_musteri_bilgisi_vermez()
    {
        await using (var iki = vt.Yeni(2))
            await new UrunService(iki).EkleAsync(new Urun { Ad = "Başkasının Ürünü", BirimFiyat = 5, StokAdedi = 1 });

        await using var db = vt.Yeni();
        var musteri = await new MusteriService(db).KayitOlAsync("Gizli Kalacak", "05550009988", "gizli123", "Gizli Takım");
        var rez = Rez(9, 2, gun: -29, musteriId: musteri.Id); // Yarın 09:00 - 11:00
        rez.Notlar = "Gizli not";
        await new RezervasyonService(db).OlusturAsync(rez);
        await new KasaService(db).ManuelHareketKaydetAsync(1234.5m, OdemeTipi.Kart, "Gizli açıklama", null);
        var bugunGiren = await BugunGiren(new KasaService(db));

        var gemini = new SahteGemini();
        var cevap = await Sohbet(db, gemini).CevaplaAsync(
            [new(true, "ilk"), new(false, "cevap"), new(true, "cevapsız kalan"), new(false, "Gemini yoğun", Hata: true), new(true, "Yarın boş mu?")]);

        Assert.Equal("Özet\nSaha 1 boş:\n• 09:00\n• 10:00", cevap);
        Assert.Equal(["ilk", "cevap", "Yarın boş mu?"], gemini.Mesajlar.Select(x => x.Metin));
        Assert.DoesNotContain("Gizli", gemini.Sistem);
        Assert.DoesNotContain("0009988", gemini.Sistem);
        Assert.DoesNotContain("Başkasının", gemini.Sistem);
        Assert.Contains("Yoğun saat zammı", gemini.Sistem);

        var tr = new System.Globalization.CultureInfo("tr-TR");
        var bugun = gemini.Sistem.Split('\n').SkipWhile(x => !x.StartsWith("Bugün (")).Skip(1).First();
        Assert.Contains($"Kasaya giren {bugunGiren.ToString(bugunGiren % 1 == 0 ? "N0" : "N2", tr)} ₺", bugun);
        var saha = (await new SahaService(db).ListeleAsync()).First(x => x.Id == 1);
        var yarin = gemini.Sistem.Split('\n').First(x => x.StartsWith(DateTime.Today.AddDays(1).ToString("d MMMM dddd", tr) + ":"));
        Assert.Contains($"{saha.Ad} 11:00-", yarin);
    }

    [Fact]
    public async Task Sohbet_anahtar_yokken_geminiye_gitmeden_hazir_ozet_verir()
    {
        await using var db = vt.Yeni();
        var gemini = new SahteGemini { YapilandirilmisMi = false };
        var cevap = await Sohbet(db, gemini).CevaplaAsync([new(true, "Merhaba")]);
        Assert.StartsWith("Gemini anahtarı tanımlı olmadığı için", cevap);
        Assert.Contains("Saha 1", cevap);
        Assert.Empty(gemini.Mesajlar);
    }

    [Fact]
    public async Task Musteri_sohbeti_bos_saat_ve_kendi_macini_gonderir_baskasinin_bilgisini_vermez()
    {
        await using var sahip = vt.Yeni();
        await using var portal = vt.Yeni(isletmeId: null);
        var hesaplar = new MusteriService(portal);
        var soran = await hesaplar.KayitOlAsync("Soran Kişi", "05550006611", "gizli123");
        var diger = await hesaplar.KayitOlAsync("Yabancı Oyuncu", "05550006622", "gizli123", "Yabancı Takım");
        // İki gün sonra: 10:00 soranın, 11:00 başkasının maçı
        await new RezervasyonService(portal).OlusturAsync(Rez(10, gun: -28, sahaId: 2, musteriId: soran.Id));
        await new RezervasyonService(portal).OlusturAsync(Rez(11, gun: -28, sahaId: 2, musteriId: diger.Id));
        await new MusteriService(sahip).NotKaydetAsync(soran.Id, "Sahibin gizli notu");
        await new KasaService(sahip).ManuelHareketKaydetAsync(98765, OdemeTipi.Nakit, "Gizli gelir", null);

        var gemini = new SahteGemini();
        await MusteriSohbeti(portal, gemini, soran.Id).CevaplaAsync([new(true, "Nerede boş saat var?")]);

        var tr = new System.Globalization.CultureInfo("tr-TR");
        var tarih = DateTime.Today.AddDays(2);
        var saha = (await new SahaService(portal).GetirAsync(2))!;
        var isletme = (await new IsletmeService(portal).GetirAsync(saha.IsletmeId))!;
        decimal Ucret(int saat) => Fiyatlandirma.Icin(isletme).Hesapla(saha, tarih, TimeSpan.FromHours(saat), TimeSpan.FromHours(saat + 1));
        string Para(decimal tutar) => tutar.ToString(tutar % 1 == 0 ? "N0" : "N2", tr) + " ₺";

        var bolum = gemini.Sistem[gemini.Sistem.IndexOf(saha.Ad, StringComparison.Ordinal)..];
        var gunBasi = $"- {tarih.ToString("d MMMM dddd", tr)}, {saha.Ad}, ";
        string Satir(string ad) => bolum.Split('\n').First(x => x.StartsWith(gunBasi + ad)).TrimEnd()[(gunBasi + ad).Length..];
        Assert.Equal($"09:00-10:00 (saati {Para(Ucret(9))}), 12:00-18:00 (saati {Para(Ucret(12))}), 18:00-23:00 (saati {Para(Ucret(18))})", Satir("boş aralıklar: "));
        Assert.Equal(string.Join(", ", Enumerable.Range(9, 14).Select(x => $"{x:00}:00 {(x is 10 or 11 ? "dolu" : Para(Ucret(x)))}")), Satir("saat saat: "));
        Assert.Contains($"{tarih.ToString("d MMMM dddd", tr)} 10:00-11:00, {isletme.Ad}, {saha.Ad}: ücret {Para(Ucret(10))}, ödenecek {Para(Ucret(10))}", gemini.Sistem);
        Assert.Contains("Yeşilvadi", gemini.Sistem); // Bütün halı sahalar sorulabilir
        // Yarından sonraki günün en ucuz sahası: Yeşilvadi'nin 1300 ₺'lik Açık Saha'sı
        var ucuzFiyat = Fiyatlandirma.Icin(isletme).Hesapla(new Saha { SaatlikUcret = 1300 }, tarih, TimeSpan.FromHours(9), TimeSpan.FromHours(10));
        var enUcuz = gemini.Sistem[gemini.Sistem.IndexOf("BELİRLİ BİR GÜNÜN EN UCUZ", StringComparison.Ordinal)..];
        var gunSatirlari = enUcuz[enUcuz.IndexOf(tarih.ToString("d MMMM dddd", tr) + ":", StringComparison.Ordinal)..].Split('\n');
        Assert.Equal($"- Yeşilvadi Halı Saha, Açık Saha, gündüz: 09:00-18:00 saati {Para(ucuzFiyat)}", gunSatirlari[1].TrimEnd());
        Assert.StartsWith("- Yeşilvadi Halı Saha, Açık Saha, akşam: ", gunSatirlari[2]);
        Assert.Contains($"toplam ödenecek tutarı: {Para(Ucret(10))}", gemini.Sistem);
        Assert.All(new[] { "Soran", "0006611", "Yabancı", "0006622", "gizli", "Gizli", "98.765" }, x => Assert.DoesNotContain(x, gemini.Sistem));
    }

    [Fact]
    public async Task Musteri_sohbeti_anahtar_yokken_bugunun_bos_saatlerini_yazar_ve_kapali_hali_sahayi_gostermez()
    {
        await using var portal = vt.Yeni(isletmeId: null);
        var isletmeler = new IsletmeService(portal);
        await isletmeler.DurumDegistirAsync(2, aktif: false);
        try
        {
            var gemini = new SahteGemini { YapilandirilmisMi = false };
            var cevap = await MusteriSohbeti(portal, gemini, 1).CevaplaAsync([new(true, "Merhaba")]);
            Assert.Contains("Merkez Halı Saha Tesisleri, Saha 1", cevap);
            Assert.DoesNotContain("Yeşilvadi", cevap);
            Assert.Empty(gemini.Mesajlar);

            var acik = new SahteGemini();
            await MusteriSohbeti(portal, acik, 1).CevaplaAsync([new(true, "Merhaba")]);
            Assert.DoesNotContain("HALI SAHA: Yeşilvadi", acik.Sistem);
        }
        finally
        {
            await isletmeler.DurumDegistirAsync(2, aktif: true);
        }
    }

    [Fact]
    public void Sohbet_cevabi_baslik_saat_ve_fiyatlarina_ayrilir()
    {
        var satirlar = SohbetCevabi.Ayir("Boş saatler:\n• Merkez, Saha 1 (Ana): 12:00-18:00 saati 1.600 ₺, 19:00-20:00 saati 1.667,50 ₺\n• Merkez, Saha 2: 09:00-11:00, 12:00-18:00\n• 17:00-18:00 saati 1.840 ₺\n• 18:00 saati 2.000 ₺\nToplam 3.840 ₺");

        Assert.Equal(new CevapSatiri(false, "", "Boş saatler:", []), satirlar[0] with { Saatler = [] });
        Assert.Equal("Merkez, Saha 1 (Ana)", satirlar[1].Baslik);
        Assert.Equal([new("12:00 – 18:00", "1.600 ₺"), new("19:00 – 20:00", "1.667,50 ₺")], satirlar[1].Saatler);
        Assert.Equal([new("09:00 – 11:00", ""), new("12:00 – 18:00", "")], satirlar[2].Saatler);
        Assert.Equal([new("17:00 – 18:00", "1.840 ₺"), new("18:00", "2.000 ₺")], satirlar[3].Saatler); // Alt alta saatler tek satırda toplanır
        Assert.Equal("Toplam 3.840 ₺", satirlar[4].Metin);
        Assert.Equal(5, satirlar.Count);
    }

    [Theory]
    [InlineData("• Saha 1: 09:00-11:00, 12:00-18:00 saati 1.300 ₺", "1.300 ₺|1.300 ₺")] // Fiyat iki aralığa da aittir
    [InlineData("• Saha 1: gündüz 09:00-18:00 saati 1.300 ₺ ve akşam 18:00-23:00 saati 1.430 ₺.", "1.300 ₺|1.430 ₺")]
    [InlineData("• Saha 1: 09:00-11:00 saati 1.300 ₺, 12:00-18:00", "")] // İkinci aralığın fiyatı belirsiz: yazı olduğu gibi kalır
    [InlineData("• Saha 1: 12:00-18:00 saati 1.300 ₺, akşam dolu", "")]
    [InlineData("12:00-18:00 arası boş, saati 1.300 ₺", "")]
    public void Sohbet_cevabinda_anlasilmayan_saatler_yazi_olarak_kalir(string cevap, string fiyatlar)
    {
        var satir = Assert.Single(SohbetCevabi.Ayir(cevap));
        Assert.Equal(fiyatlar, string.Join('|', satir.Saatler.Select(x => x.Fiyat)));
        Assert.Equal(fiyatlar == "", satir.Metin != "");
    }

    [Theory]
    [InlineData(null, typeof(SahipSohbetService))]
    [InlineData(1, typeof(MusteriSohbetService))]
    public void Sohbetin_verisini_oturumun_rolu_belirler(int? musteriId, Type beklenen)
    {
        var kayitlar = new ServiceCollection();
        kayitlar.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        kayitlar.AddSingleton<IMusteriBaglami>(new MusteriOturumu(musteriId));
        kayitlar.AddTransient(_ => vt.Yeni(isletmeId: null));
        kayitlar.AddHaliSahaBusiness();
        using var saglayici = kayitlar.BuildServiceProvider();
        Assert.IsType(beklenen, saglayici.GetRequiredService<ISohbetService>());
    }

    private sealed record MusteriOturumu(int? MusteriId) : IMusteriBaglami;

    private static MusteriSohbetService MusteriSohbeti(HaliSaha.Data.Context.HaliSahaDbContext db, IGeminiAiService gemini, int musteriId) =>
        new(gemini, new IsletmeService(db), new SahaService(db), new UrunService(db), new AnalizService(db), new RezervasyonService(db), new MusteriOturumu(musteriId));

    private static SahipSohbetService Sohbet(HaliSaha.Data.Context.HaliSahaDbContext db, IGeminiAiService gemini) =>
        new(gemini, new AnalizService(db), new RezervasyonService(db), new KasaService(db), new UrunService(db), new SahaService(db), new IsletmeService(db));

    private sealed class SahteHttp(Func<HttpRequestMessage, HttpResponseMessage> yanitla) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal) =>
            Task.FromResult(yanitla(istek));
    }

    private sealed class SahteGemini : IGeminiAiService
    {
        public bool YapilandirilmisMi { get; init; } = true;
        public string Sistem { get; private set; } = "";
        public IReadOnlyList<SohbetMesaji> Mesajlar { get; private set; } = [];

        public Task<string> YanitUretAsync(string sistemBaglami, IReadOnlyList<SohbetMesaji> mesajlar)
        {
            (Sistem, Mesajlar) = (sistemBaglami, mesajlar);
            return Task.FromResult("## Özet\n**Saha 1** boş:\n* 09:00\n- 10:00");
        }
    }
}
