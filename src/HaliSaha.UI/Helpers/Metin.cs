using System.Globalization;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;

namespace HaliSaha.UI.Helpers;

/// <summary>Ekranda görünen ortak yazılar: sütun adları, durumlar, para, tarih ve saat biçimleri.</summary>
public static class Metin
{
    public static readonly CultureInfo Tr = new("tr-TR");

    private static readonly Dictionary<string, string> Sutunlar = new()
    {
        ["Musteri"] = "Müşteri", ["Aciklama"] = "Açıklama", ["Urun"] = "Ürün",
        ["KritikSeviye"] = "Uyarı Sınırı", ["Takim"] = "Takım", ["Bos"] = "Boş Saat", ["Dolu"] = "Dolu Saat",
        ["Oneri"] = "Öneri", ["Tip"] = "Ödeme Türü", ["Kaynak"] = "Nereden", ["Kalan"] = "Kalan Borç",
        ["Ucret"] = "Saatlik Ücret", ["CalismaSaati"] = "Çalışma Saati", ["Ekstra"] = "Sipariş", ["Ciro"] = "Tutar",
        ["Telefon"] = "Telefon", ["HaliSaha"] = "Halı Saha", ["HaliSahalar"] = "Oynadığı Halı Sahalar", ["SahaAdi"] = "Saha",
        ["KullaniciAdi"] = "Kullanıcı Adı", ["Musteriler"] = "Müşteri", ["Sahalar"] = "Saha", ["Mac"] = "Maç",
        ["Bugun"] = "Bugünkü Maç", ["SonAy"] = "Son 30 Gün Maç"
    };

    public static string Sutun(string alan, string varsayilan) => Sutunlar.GetValueOrDefault(alan, varsayilan);

    public static string Para(decimal tutar) => tutar.ToString(tutar % 1 == 0 ? "N0" : "N2", Tr) + " ₺";

    public static string Saat(TimeSpan saat) => $"{(int)saat.TotalHours:00}:{saat.Minutes:00}";

    public static string SaatAraligi(TimeSpan bas, TimeSpan bit) => $"{Saat(bas)} – {Saat(bit)}";

    public static string Gun(DateTime tarih) => tarih.Date == DateTime.Today ? "Bugün"
        : tarih.Date == DateTime.Today.AddDays(1) ? "Yarın" : tarih.ToString("d MMMM dddd", Tr);

    public static string Odeme(OdemeTipi tip) => tip == OdemeTipi.Kart ? "Kart" : tip == OdemeTipi.Havale ? "Havale" : "Nakit";

    /// <summary>Fiyatın altındaki açıklama: "Zam dahil: hafta sonu +%15".</summary>
    public static string Zam(string aciklama) => aciklama == "" ? "" : "Zam dahil: " + aciklama;

    /// <summary>Rezervasyonun ödeme bilgisiyle birlikte okunan durumu.</summary>
    public static string Durum(Rezervasyon r) => r.Durum switch
    {
        RezervasyonDurumu.Iptal => "İptal",
        _ when r.KalanTutar > 0 => "Ödeme bekliyor",
        _ => r.Oynandi ? "Tamamlandı" : "Ödendi"
    };

    public static RozetTuru DurumRengi(string durum) => durum switch
    {
        "Ödendi" or "Yeterli" or "Açık" => RozetTuru.Yesil,
        "Ödeme bekliyor" or "Azaldı" => RozetTuru.Sari,
        "İptal" or "Tükendi" => RozetTuru.Kirmizi,
        _ => RozetTuru.Gri
    };
}
