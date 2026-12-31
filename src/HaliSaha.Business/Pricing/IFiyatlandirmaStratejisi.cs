using HaliSaha.Data.Entities;

namespace HaliSaha.Business.Pricing;

/// <summary>
/// Çok biçimlilik: farklı fiyatlandırma stratejileri aynı arayüz üzerinden çalışır.
/// </summary>
public interface IFiyatlandirmaStratejisi
{
    decimal Hesapla(Saha saha, DateTime tarih, TimeSpan baslangic, TimeSpan bitis);

    /// <summary>Fiyata eklenen zamlar, örneğin "hafta sonu +%15". Zam yoksa boştur.</summary>
    string ZamAciklamasi(DateTime tarih, TimeSpan baslangic, TimeSpan bitis);
}

/// <summary>Ek ücret almayan halı saha: saatlik ücret çarpı süre.</summary>
public class StandartFiyatlandirma : IFiyatlandirmaStratejisi
{
    public decimal Hesapla(Saha saha, DateTime tarih, TimeSpan baslangic, TimeSpan bitis) =>
        Math.Round(saha.SaatlikUcret * Fiyatlandirma.Saat(baslangic, bitis), 2);

    public string ZamAciklamasi(DateTime tarih, TimeSpan baslangic, TimeSpan bitis) => "";
}

/// <summary>
/// Hafta sonu maçın tamamına, akşam yalnızca 18:00'den sonraki saatlere ek ücret ekler.
/// </summary>
public class YogunSaatFiyatlandirma : IFiyatlandirmaStratejisi
{
    private const decimal AksamZammi = 0.10m, HaftaSonuZammi = 0.15m;
    public static readonly TimeSpan AksamBaslangici = TimeSpan.FromHours(18);

    public decimal Hesapla(Saha saha, DateTime tarih, TimeSpan baslangic, TimeSpan bitis)
    {
        var saat = Fiyatlandirma.Saat(baslangic, bitis);
        var haftaSonu = HaftaSonu(tarih) ? HaftaSonuZammi : 0;
        return Math.Round(saha.SaatlikUcret * (saat * (1 + haftaSonu) + AksamSaati(baslangic, bitis) * AksamZammi), 2);
    }

    public string ZamAciklamasi(DateTime tarih, TimeSpan baslangic, TimeSpan bitis)
    {
        var zamlar = new List<string>();
        if (HaftaSonu(tarih)) zamlar.Add($"hafta sonu +%{HaftaSonuZammi * 100:0}");
        if (AksamSaati(baslangic, bitis) > 0) zamlar.Add($"18:00 sonrası +%{AksamZammi * 100:0}");
        return string.Join(", ", zamlar);
    }

    private static bool HaftaSonu(DateTime tarih) => tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    private static decimal AksamSaati(TimeSpan baslangic, TimeSpan bitis) =>
        bitis <= AksamBaslangici ? 0 : Fiyatlandirma.Saat(baslangic > AksamBaslangici ? baslangic : AksamBaslangici, bitis);
}

public static class Fiyatlandirma
{
    /// <summary>Halı sahanın ayarına göre kullanılacak strateji.</summary>
    public static IFiyatlandirmaStratejisi Icin(Isletme isletme) =>
        isletme.YogunSaatZammi ? new YogunSaatFiyatlandirma() : new StandartFiyatlandirma();

    internal static decimal Saat(TimeSpan baslangic, TimeSpan bitis) => bitis > baslangic
        ? (decimal)(bitis - baslangic).TotalHours
        : throw new ArgumentException("Bitiş saati başlangıçtan sonra olmalıdır.");
}
