namespace HaliSaha.Business.Models;

/// <summary>Halı saha ve sahibinin hesabı için süper adminin doldurduğu form.</summary>
public class IsletmeBilgisi
{
    public int? IsletmeId { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Adres { get; set; }
    public string? Telefon { get; set; }
    public string SahipAdSoyad { get; set; } = string.Empty;
    public string KullaniciAdi { get; set; } = string.Empty;

    /// <summary>Düzenlemede boş bırakılırsa şifre değişmez.</summary>
    public string? Sifre { get; set; }
}

public class IsletmeOzeti
{
    public int IsletmeId { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Adres { get; set; }
    public string? Telefon { get; set; }
    public bool Aktif { get; set; }
    public string SahipAdSoyad { get; set; } = string.Empty;
    public string KullaniciAdi { get; set; } = string.Empty;
    public int SahaSayisi { get; set; }
    public int MusteriSayisi { get; set; }
    public int BugunMac { get; set; }
    public int DonemMac { get; set; }
    public decimal DonemOdeme { get; set; }

    /// <summary>Henüz oynanmamış maçlar; halı saha kapatılırken uyarı için.</summary>
    public int YaklasanMac { get; set; }
}

/// <summary>Süper adminin müşteri listesindeki satır.</summary>
public class MusteriOzeti
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string? TakimAdi { get; set; }
    public bool Aktif { get; set; }
    public DateTime KayitTarihi { get; set; }
    public List<string> HaliSahalar { get; set; } = new();
    public int MacSayisi { get; set; }
}
