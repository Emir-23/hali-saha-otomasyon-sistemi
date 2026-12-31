using HaliSaha.Data.Enums;

namespace HaliSaha.Data.Entities;

public class Rezervasyon : BaseEntity
{
    public int SahaId { get; set; }
    public Saha Saha { get; set; } = null!;

    public int MusteriId { get; set; }
    public Musteri Musteri { get; set; } = null!;

    public DateTime Tarih { get; set; }
    public TimeSpan BaslangicSaati { get; set; }
    public TimeSpan BitisSaati { get; set; }
    public RezervasyonDurumu Durum { get; set; } = RezervasyonDurumu.Onaylandi;
    public decimal Tutar { get; set; }
    public string? Notlar { get; set; }

    public int? OlusturanKullaniciId { get; set; }
    public Kullanici? OlusturanKullanici { get; set; }

    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();
    public ICollection<Satis> Satislar { get; set; } = new List<Satis>();

    /// <summary>Rezervasyona bağlı, ödenmemiş ekstra siparişlerin tutarı.</summary>
    public decimal EkstraKalan => Satislar.Where(s => s.Aktif).Sum(s => s.KalanTutar);

    /// <summary>Saha ücreti ve ekstralar dahil kalan borç. Odemeler ve Satislar yüklenmiş olmalıdır.</summary>
    public decimal KalanTutar => Math.Max(0, Tutar - Odemeler.Sum(o => o.Tutar)) + EkstraKalan;

    public DateTime BaslangicDateTime => Tarih.Date + BaslangicSaati;
    public DateTime BitisDateTime => Tarih.Date + BitisSaati;

    /// <summary>Saati geçen maç oynanmış sayılır; ayrıca işaretlenmez.</summary>
    public bool Oynandi => Durum != RezervasyonDurumu.Iptal && BitisDateTime <= DateTime.Now;
}
