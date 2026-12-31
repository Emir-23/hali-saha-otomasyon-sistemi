using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;

namespace HaliSaha.UI.Helpers;

public static class Oturum
{
    /// <summary>Süper admin veya halı saha sahibi.</summary>
    public static Kullanici? AktifKullanici { get; private set; }
    public static Musteri? AktifMusteri { get; private set; }

    /// <summary>Müşterinin ekranlarda seçtiği halı saha; sayfa değişince seçim korunur.</summary>
    public static int? MusteriIsletmeId { get; set; }

    /// <summary>Sahibin veya müşterinin yapay zekâ sohbeti; oturumla başlar, oturumla biter.</summary>
    public static Sohbet Sohbet { get; private set; } = new();

    public static bool GirisYapildi => AktifKullanici is not null || AktifMusteri is not null;
    public static bool SuperAdminMi => AktifKullanici?.Rol == KullaniciRol.SuperAdmin;
    public static bool MusteriMi => AktifMusteri is not null;
    public static string IsletmeAdi => AktifKullanici?.Isletme?.Ad ?? "";

    public static void Baslat(Kullanici kullanici)
    {
        Bitir();
        AktifKullanici = kullanici;
    }

    public static void BaslatMusteri(Musteri musteri)
    {
        Bitir();
        AktifMusteri = musteri;
    }

    public static void Bitir()
    {
        AktifKullanici = null;
        AktifMusteri = null;
        MusteriIsletmeId = null;
        Sohbet = new Sohbet();
    }
}

/// <summary>Halı saha sahibi giriş yapınca bütün veritabanı sorgularını kendi işletmesiyle sınırlar; müşteri sohbetine de müşteriyi bildirir.</summary>
public sealed class OturumBaglami : IIsletmeBaglami, IMusteriBaglami
{
    public int? IsletmeId => Oturum.AktifKullanici?.IsletmeId;
    public int? MusteriId => Oturum.AktifMusteri?.Id;
}
