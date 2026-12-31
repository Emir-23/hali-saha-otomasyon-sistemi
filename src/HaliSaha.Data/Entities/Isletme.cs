namespace HaliSaha.Data.Entities;

/// <summary>Bir halı saha işletmesi. Sahalar, ürünler, satışlar ve kasa buna bağlıdır.</summary>
public class Isletme : BaseEntity
{
    public string Ad { get; set; } = string.Empty;
    public string? Adres { get; set; }
    public string? Telefon { get; set; }

    /// <summary>Akşam ve hafta sonu ek ücreti. Açıkken bütün rezervasyonlara kendiliğinden uygulanır.</summary>
    public bool YogunSaatZammi { get; set; } = true;

    public ICollection<Saha> Sahalar { get; set; } = new List<Saha>();
    public ICollection<Kullanici> Kullanicilar { get; set; } = new List<Kullanici>();
    public ICollection<IsletmeMusteri> Musteriler { get; set; } = new List<IsletmeMusteri>();
}
