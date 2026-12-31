using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data.Seed;

/// <summary>Şemayı günceller; veritabanı boşsa deneme hesaplarını ve örnek kayıtları ekler.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(HaliSahaDbContext db)
    {
        await SemaGuncelleyici.GuncelleAsync(db);

        if (!await db.Isletmeler.AnyAsync())
            await OrnekIsletmeleriEkleAsync(db);
        await HesaplariEkleAsync(db);
        if (!await db.Musteriler.AnyAsync())
            await OrnekMusterileriEkleAsync(db);
    }

    /// <summary>Süper admin ve ilk halı sahanın sahibi yoksa eklenir; şifreler README'de yazar.</summary>
    private static async Task HesaplariEkleAsync(HaliSahaDbContext db)
    {
        if (!await db.Kullanicilar.AnyAsync(x => x.Rol == KullaniciRol.SuperAdmin))
            db.Kullanicilar.Add(new Kullanici
            {
                KullaniciAdi = "admin", AdSoyad = "Sistem Yöneticisi",
                Rol = KullaniciRol.SuperAdmin, SifreHash = SifreHasher.Hashle("admin123")
            });

        if (!await db.Kullanicilar.AnyAsync(x => x.Rol == KullaniciRol.HaliSahaSahibi))
        {
            var isletmeler = await db.Isletmeler.OrderBy(x => x.Id).Take(2).ToListAsync();
            var hesaplar = new[] { ("sahip", "Kemal Aydın"), ("sahip2", "Selin Koç") };
            foreach (var (isletme, (kullaniciAdi, adSoyad)) in isletmeler.Zip(hesaplar))
                db.Kullanicilar.Add(new Kullanici
                {
                    KullaniciAdi = kullaniciAdi, AdSoyad = adSoyad, IsletmeId = isletme.Id,
                    Rol = KullaniciRol.HaliSahaSahibi, SifreHash = SifreHasher.Hashle("sahip123")
                });
        }

        await db.SaveChangesAsync();
    }

    private static async Task OrnekIsletmeleriEkleAsync(HaliSahaDbContext db)
    {
        var merkez = new Isletme { Ad = "Merkez Halı Saha Tesisleri", Adres = "Çarşı Mah. İstasyon Cad. No: 12", Telefon = "0424 111 22 33" };
        var yesilvadi = new Isletme { Ad = "Yeşilvadi Halı Saha", Adres = "Yeşilvadi Mah. Park Sok. No: 5", Telefon = "0424 444 55 66" };
        db.Isletmeler.AddRange(merkez, yesilvadi);
        await db.SaveChangesAsync();

        db.Sahalar.AddRange(
            new Saha { IsletmeId = merkez.Id, Ad = "Saha 1 (Ana)", Aciklama = "7v7 • FIFA standart sentetik çim • LED aydınlatma", SaatlikUcret = 1600 },
            new Saha { IsletmeId = merkez.Id, Ad = "Saha 2 (Kuzey)", Aciklama = "6v6 • Kapalı tavan • Tribün ve skorboard", SaatlikUcret = 1450 },
            new Saha { IsletmeId = merkez.Id, Ad = "Saha 3 (VIP)", Aciklama = "7v7 • Özel soyunma odası • Maç kayıt kamerası", SaatlikUcret = 1850 });
        await db.SaveChangesAsync();
        db.Sahalar.AddRange(
            new Saha { IsletmeId = yesilvadi.Id, Ad = "Açık Saha", Aciklama = "7v7 • Açık hava • Gece aydınlatması", SaatlikUcret = 1300 },
            new Saha { IsletmeId = yesilvadi.Id, Ad = "Kapalı Saha", Aciklama = "6v6 • Isıtmalı kapalı alan", SaatlikUcret = 1500 });

        db.Urunler.AddRange(
            new Urun { IsletmeId = merkez.Id, Ad = "Su 0.5L", Kategori = "İçecek", BirimFiyat = 15, StokAdedi = 100 },
            new Urun { IsletmeId = merkez.Id, Ad = "Kola 330ml", Kategori = "İçecek", BirimFiyat = 35, StokAdedi = 50 },
            new Urun { IsletmeId = merkez.Id, Ad = "Enerji İçeceği", Kategori = "İçecek", BirimFiyat = 55, StokAdedi = 30 },
            new Urun { IsletmeId = merkez.Id, Ad = "Top Kiralama", Kategori = "Kiralama", BirimFiyat = 50, StokAdedi = 20 },
            new Urun { IsletmeId = merkez.Id, Ad = "Yelek Kiralama", Kategori = "Kiralama", BirimFiyat = 30, StokAdedi = 40 },
            new Urun { IsletmeId = merkez.Id, Ad = "Çorap", Kategori = "Ekipman", BirimFiyat = 80, StokAdedi = 25 });
        await db.SaveChangesAsync();
        db.Urunler.AddRange(
            new Urun { IsletmeId = yesilvadi.Id, Ad = "Su 0.5L", Kategori = "İçecek", BirimFiyat = 12, StokAdedi = 80 },
            new Urun { IsletmeId = yesilvadi.Id, Ad = "Ayran", Kategori = "İçecek", BirimFiyat = 20, StokAdedi = 60 },
            new Urun { IsletmeId = yesilvadi.Id, Ad = "Yelek Kiralama", Kategori = "Kiralama", BirimFiyat = 25, StokAdedi = 30 });
        await db.SaveChangesAsync();
    }

    private static async Task OrnekMusterileriEkleAsync(HaliSahaDbContext db)
    {
        var sifre = SifreHasher.Hashle("123456");
        var isletme = await db.Isletmeler.OrderBy(x => x.Id).FirstAsync();

        async Task<Musteri> Ekle(string ad, string telefon, string? takim = null, string? email = null, string? not = null)
        {
            var m = new Musteri { AdSoyad = ad, Telefon = telefon, TakimAdi = takim, Email = email, SifreHash = sifre };
            m.Isletmeler.Add(new IsletmeMusteri { IsletmeId = isletme.Id, Notlar = not });
            db.Musteriler.Add(m);
            await db.SaveChangesAsync(); // Numaralar yazıldığı sırayla verilsin
            return m;
        }

        var burak = await Ekle("Burak Yılmaz", "0532 418 92 10", "Yıldızlar FC", "burak.yilmaz@ornek.com");
        var ahmet = await Ekle("Ahmet Yılmaz", "0532 111 22 33", email: "ahmet@mail.com");
        await Ekle("Mehmet Demir", "0532 444 55 66");
        await Ekle("Can Öz", "0532 777 88 99", not: "Salı akşamları düzenli");

        var sahalar = await db.Sahalar.Where(x => x.IsletmeId == isletme.Id).OrderBy(x => x.Id).Take(2).ToListAsync();
        if (sahalar.Count < 2 || await db.Rezervasyonlar.AnyAsync()) return;

        Rezervasyon Mac(Saha saha, Musteri musteri, int gun, int saat) => new()
        {
            SahaId = saha.Id, MusteriId = musteri.Id, Tarih = DateTime.Today.AddDays(gun),
            BaslangicSaati = TimeSpan.FromHours(saat), BitisSaati = TimeSpan.FromHours(saat + 1),
            Durum = RezervasyonDurumu.Onaylandi,
            // Örnek maçların hepsi akşamdadır: yoğun saat zammıyla aynı tutar yazılır
            Tutar = saha.SaatlikUcret * (DateTime.Today.AddDays(gun).DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 1.25m : 1.10m)
        };
        db.Rezervasyonlar.AddRange(Mac(sahalar[0], burak, 0, 18), Mac(sahalar[0], ahmet, 0, 20), Mac(sahalar[1], burak, 1, 19));
        await db.SaveChangesAsync();
    }
}
