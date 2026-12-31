using HaliSaha.Data.Enums;

namespace HaliSaha.Data.Entities;

public class Kullanici : BaseEntity
{
    public string KullaniciAdi { get; set; } = string.Empty;
    public string SifreHash { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public KullaniciRol Rol { get; set; } = KullaniciRol.HaliSahaSahibi;

    /// <summary>Sahibin yönettiği halı saha; süper adminde null.</summary>
    public int? IsletmeId { get; set; }
    public Isletme? Isletme { get; set; }
}
