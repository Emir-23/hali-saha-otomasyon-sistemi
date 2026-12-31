namespace HaliSaha.Data.Enums;

public enum KullaniciRol
{
    /// <summary>Halı sahaları, sahiplerini ve müşteri hesaplarını yönetir.</summary>
    SuperAdmin = 1,

    // 2 numarası kaldırılan personel rolüne aitti; eski kayıtlar karışmasın diye yeniden kullanılmaz.

    /// <summary>Yalnızca kendi halı sahasını yönetir.</summary>
    HaliSahaSahibi = 3
}
