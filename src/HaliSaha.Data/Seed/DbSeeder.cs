using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(HaliSahaDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await SchemaYamaAsync(db);

        if (!await db.Kullanicilar.AnyAsync())
        {
            db.Kullanicilar.AddRange(
                new Kullanici
                {
                    KullaniciAdi = "admin",
                    AdSoyad = "Sistem Yöneticisi",
                    Rol = KullaniciRol.Admin,
                    SifreHash = SifreHasher.Hashle("admin123")
                },
                new Kullanici
                {
                    KullaniciAdi = "gorevli",
                    AdSoyad = "Saha Görevlisi",
                    Rol = KullaniciRol.Gorevli,
                    SifreHash = SifreHasher.Hashle("gorevli123")
                });
        }

        if (!await db.Sahalar.AnyAsync())
        {
            db.Sahalar.AddRange(
                new Saha { Ad = "Saha 1 (Ana)", Aciklama = "7v7 • FIFA standart sentetik çim • LED aydınlatma", SaatlikUcret = 1600 },
                new Saha { Ad = "Saha 2 (Kuzey)", Aciklama = "6v6 • Kapalı tavan • Tribün ve skorboard", SaatlikUcret = 1450 },
                new Saha { Ad = "Saha 3 (VIP)", Aciklama = "7v7 • Özel soyunma odası • Maç kayıt kamerası", SaatlikUcret = 1850 });
        }

        if (!await db.Urunler.AnyAsync())
        {
            db.Urunler.AddRange(
                new Urun { Ad = "Su 0.5L", Kategori = "İçecek", BirimFiyat = 15, StokAdedi = 100 },
                new Urun { Ad = "Kola 330ml", Kategori = "İçecek", BirimFiyat = 35, StokAdedi = 50 },
                new Urun { Ad = "Enerji İçeceği", Kategori = "İçecek", BirimFiyat = 55, StokAdedi = 30 },
                new Urun { Ad = "Top Kiralama", Kategori = "Kiralama", BirimFiyat = 50, StokAdedi = 20 },
                new Urun { Ad = "Yelek Kiralama", Kategori = "Kiralama", BirimFiyat = 30, StokAdedi = 40 },
                new Urun { Ad = "Çorap", Kategori = "Ekipman", BirimFiyat = 80, StokAdedi = 25 });
        }

        if (!await db.Musteriler.AnyAsync())
        {
            var musteriSifre = SifreHasher.Hashle("123456");
            db.Musteriler.AddRange(
                new Musteri
                {
                    AdSoyad = "Burak Yılmaz",
                    Telefon = "0532 418 92 10",
                    Email = "burak.yilmaz@ornek.com",
                    TakimAdi = "Yıldızlar FC",
                    SifreHash = musteriSifre,
                    SmsHatirlatma = true,
                    BosSahaBildirim = true
                },
                new Musteri
                {
                    AdSoyad = "Ahmet Yılmaz",
                    Telefon = "0532 111 22 33",
                    Email = "ahmet@mail.com",
                    SifreHash = musteriSifre
                },
                new Musteri
                {
                    AdSoyad = "Mehmet Demir",
                    Telefon = "0532 444 55 66",
                    SifreHash = musteriSifre
                },
                new Musteri
                {
                    AdSoyad = "Can Öz",
                    Telefon = "0532 777 88 99",
                    Notlar = "Salı akşamları düzenli",
                    SifreHash = musteriSifre
                });
        }

        await db.SaveChangesAsync();

        if (!await db.Rezervasyonlar.AnyAsync())
        {
            var saha1 = await db.Sahalar.OrderBy(x => x.Id).FirstAsync();
            var saha2 = await db.Sahalar.OrderBy(x => x.Id).Skip(1).FirstAsync();
            var musteri1 = await db.Musteriler.OrderBy(x => x.Id).FirstAsync();
            var musteri2 = await db.Musteriler.OrderBy(x => x.Id).Skip(1).FirstAsync();
            var bugun = DateTime.Today;

            db.Rezervasyonlar.AddRange(
                new Rezervasyon
                {
                    SahaId = saha1.Id,
                    MusteriId = musteri1.Id,
                    Tarih = bugun,
                    BaslangicSaati = new TimeSpan(18, 0, 0),
                    BitisSaati = new TimeSpan(19, 0, 0),
                    Durum = RezervasyonDurumu.Onaylandi,
                    Tutar = saha1.SaatlikUcret
                },
                new Rezervasyon
                {
                    SahaId = saha1.Id,
                    MusteriId = musteri2.Id,
                    Tarih = bugun,
                    BaslangicSaati = new TimeSpan(20, 0, 0),
                    BitisSaati = new TimeSpan(21, 0, 0),
                    Durum = RezervasyonDurumu.Onaylandi,
                    Tutar = saha1.SaatlikUcret
                },
                new Rezervasyon
                {
                    SahaId = saha2.Id,
                    MusteriId = musteri1.Id,
                    Tarih = bugun.AddDays(1),
                    BaslangicSaati = new TimeSpan(19, 0, 0),
                    BitisSaati = new TimeSpan(20, 0, 0),
                    Durum = RezervasyonDurumu.Onaylandi,
                    Tutar = saha2.SaatlikUcret
                });

            await db.SaveChangesAsync();
        }
    }

    private static async Task SchemaYamaAsync(HaliSahaDbContext db)
    {
        await TryAlterAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `TakimAdi` varchar(120) NULL");
        await TryAlterAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `SifreHash` varchar(128) NULL");
        await TryAlterAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `SmsHatirlatma` tinyint(1) NOT NULL DEFAULT 1");
        await TryAlterAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `BosSahaBildirim` tinyint(1) NOT NULL DEFAULT 1");
    }

    private static async Task TryAlterAsync(HaliSahaDbContext db, string sql)
    {
        try { await db.Database.ExecuteSqlRawAsync(sql); }
        catch { /* kolon zaten var */ }
    }
}
