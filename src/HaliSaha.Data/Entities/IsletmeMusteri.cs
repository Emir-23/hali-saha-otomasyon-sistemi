namespace HaliSaha.Data.Entities;

/// <summary>
/// Halı saha ile müşteri arasındaki çoka çok bağ. Müşteri tek hesapla birden çok halı sahada oynar;
/// her halı saha yalnızca kendi müşterilerini ve kendi notunu görür.
/// </summary>
public class IsletmeMusteri
{
    public int IsletmeId { get; set; }
    public Isletme Isletme { get; set; } = null!;

    public int MusteriId { get; set; }
    public Musteri Musteri { get; set; } = null!;

    public string? Notlar { get; set; }
}
