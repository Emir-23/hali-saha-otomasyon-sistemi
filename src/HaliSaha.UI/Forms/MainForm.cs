using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Halı saha sahibinin penceresi; yalnızca kendi halı sahasının kayıtlarını gösterir.</summary>
public class MainForm : KabukForm
{
    public MainForm(IServiceProvider services)
        : base(services, Oturum.AktifKullanici?.AdSoyad ?? "", "Halı Saha Sahibi", Oturum.IsletmeAdi, Menu())
    {
    }

    private static (string?, Sayfa[])[] Menu()
    {
        var bugun = DateTime.Now.ToString("d MMMM yyyy, dddd", Metin.Tr);
        var anaSayfa = new Sayfa("ana", "Ana Sayfa", bugun, Simge.AnaSayfa, typeof(DashboardForm));
        var rezervasyon = new Sayfa("rezervasyon", "Rezervasyonlar", "Boş saate tıklayıp rezervasyon ekleyin, dolu saate tıklayıp ayrıntısını görün", Simge.Takvim, typeof(RezervasyonForm));
        var satis = new Sayfa("satis", "Ürün Satışı", "Ürüne tıklayın, sepete eklensin", Simge.Sepet, typeof(SatisForm));
        var kasa = new Sayfa("kasa", "Kasa", "Rezervasyon ödemesi alın, gelir ve giderleri görün", Simge.Kasa, typeof(KasaForm));
        var musteri = new Sayfa("musteri", "Müşteriler", "Halı sahanızda rezervasyonu olan müşteriler", Simge.Kisiler, typeof(MusteriForm));

        return
        [
            ("GÜNLÜK İŞLER", [anaSayfa, rezervasyon, satis, kasa]),
            ("KAYITLAR", [
                musteri,
                new("urun", "Ürünler ve Stok", "Düzenlemek için listeden ürün seçin", Simge.Kutu, typeof(UrunForm)),
                new("saha", "Sahalar", "Düzenlemek için bir sahaya tıklayın", Simge.Saha, typeof(SahaForm))
            ]),
            ("YÖNETİM", [
                new("rapor", "Raporlar", "Gelir, doluluk ve ürün satışları", Simge.Grafik, typeof(RaporForm)),
                new("ai", "Yapay Zekâ Sohbeti", "Halı sahanızla ilgili sorularınızı Gemini cevaplasın", Simge.Fikir, typeof(SahipSohbetForm)),
                new("ayarlar", "Ayarlar", "Halı saha bilgileri, fiyat zammı, şifre ve görünüm", Simge.Ayar, typeof(AyarlarForm))
            ])
        ];
    }
}
