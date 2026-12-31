namespace HaliSaha.Data.Entities;

public class Urun : BaseEntity, IIsletmeKaydi
{
    public int IsletmeId { get; set; }
    public Isletme Isletme { get; set; } = null!;

    public string Ad { get; set; } = string.Empty;
    public string? Kategori { get; set; }
    public decimal BirimFiyat { get; set; }
    public int StokAdedi { get; set; }
    public int KritikStok { get; set; } = 5;

    public ICollection<SatisDetay> SatisDetaylari { get; set; } = new List<SatisDetay>();
}
