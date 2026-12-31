using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşterinin kendi rezervasyon ve siparişlerini yönettiği pencere.</summary>
public class MusteriShellForm : KabukForm
{
    public MusteriShellForm(IServiceProvider services)
        : base(services, Oturum.AktifMusteri?.AdSoyad ?? "", "Müşteri", "Müşteri Paneli", (null, [
            new("ana", "Ana Sayfa", DateTime.Now.ToString("d MMMM yyyy, dddd", Metin.Tr), Simge.AnaSayfa, typeof(MusteriAnaSayfaForm)),
            new("rezerve", "Rezervasyon Yap", "Halı saha, gün ve saat seçin; ödemeyi tesiste yapın", Simge.Takvim, typeof(MusteriRezerveForm)),
            new("rezervasyonlarim", "Rezervasyonlarım", "Yaklaşan ve geçmiş maçlarınız", Simge.Liste, typeof(MusteriRezervasyonlarimForm)),
            new("siparis", "Ürün Siparişi", "Siparişiniz maç saatinde saha kenarında hazır olur", Simge.Sepet, typeof(MusteriSiparisForm)),
            new("ai", "Yapay Zekâ Sohbeti", "Boş saat, fiyat ve maçlarınızla ilgili sorularınızı Gemini cevaplasın", Simge.Fikir, typeof(MusteriSohbetForm)),
            new("profil", "Profilim", "İletişim ve takım bilgileriniz", Simge.Kisi, typeof(MusteriProfilForm))
        ]))
    {
    }
}
