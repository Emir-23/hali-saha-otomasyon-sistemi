namespace HaliSaha.Data.Entities;

public class Satis : BaseEntity, IIsletmeKaydi
{
    public int IsletmeId { get; set; }
    public Isletme Isletme { get; set; } = null!;

    public DateTime SatisTarihi { get; set; } = DateTime.Now;
    public decimal ToplamTutar { get; set; }

    public int? MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public int? RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }

    public int? SatisiYapanKullaniciId { get; set; }
    public Kullanici? SatisiYapanKullanici { get; set; }

    public ICollection<SatisDetay> Detaylar { get; set; } = new List<SatisDetay>();
    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

    /// <summary>Tahsil edilmemiş tutar. Odemeler yüklenmiş olmalıdır.</summary>
    public decimal KalanTutar => Math.Max(0, ToplamTutar - Odemeler.Sum(o => o.Tutar));
}
