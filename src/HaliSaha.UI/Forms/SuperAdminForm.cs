using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Süper admin penceresi: halı sahalar, sahipleri, müşteri hesapları ve sistem ayarları.</summary>
public class SuperAdminForm : KabukForm
{
    public SuperAdminForm(IServiceProvider services)
        : base(services, Oturum.AktifKullanici?.AdSoyad ?? "", "Süper Admin", "Süper Admin Paneli", (null, [
            new("ana", "Genel Durum", DateTime.Now.ToString("d MMMM yyyy, dddd", Metin.Tr), Simge.AnaSayfa, typeof(GenelDurumForm)),
            new("isletme", "Halı Sahalar", "Halı saha ve sahibinin hesabını ekleyin, düzenleyin veya kapatın", Simge.Saha, typeof(IsletmeForm)),
            new("hesaplar", "Müşteri Hesapları", "Bütün halı sahaların müşterileri", Simge.Kisiler, typeof(MusteriHesaplariForm)),
            new("ayarlar", "Ayarlar", "Yapay zekâ, yedekleme, şifre ve görünüm", Simge.Ayar, typeof(SistemAyarlariForm))
        ]))
    {
    }
}
