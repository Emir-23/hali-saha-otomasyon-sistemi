using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Halı saha sahibi gelir, boş saat ve stok durumunu sorar.</summary>
public class SahipSohbetForm : SohbetForm
{
    private readonly ISahaService _sahaService;

    public SahipSohbetForm(ISohbetService sohbetService, ISahaService sahaService, IGeminiAiService gemini)
        : base(sohbetService, $"Merhaba {Oturum.AktifKullanici?.AdSoyad.Split(' ')[0]}, neye bakalım?",
            gemini.YapilandirilmisMi
                ? "Kasa, rezervasyon, ürün ve boş saatlerinizi sorun. Müşterilerin adı ve telefonu yapay zekâya gönderilmez."
                : "Gemini anahtarı tanımlı olmadığı için şimdilik yalnızca hazır özet gösterilir. Anahtarı süper admin, Ayarlar sayfasından ekler.",
            "Yapay zekâ yanılabilir. Kesin rakamlar Kasa ve Raporlar sayfalarındadır.",
            [
                new("Bu ay kasaya ne kadar girdi?", "Nakit, kart ve havale toplamı", Simge.Kasa),
                new("Yarın hangi saatler boş?", "Sahalara göre boş saatler", Simge.Saat),
                new("Hangi ürünler bitmek üzere?", "Stok sınırına yaklaşan ürünler", Simge.Kutu),
                new("Boş saatleri nasıl doldurabilirim?", "Doluluğunuza göre öneriler", Simge.Grafik)
            ])
        => _sahaService = sahaService;

    protected override async Task<bool> HazirMiAsync()
    {
        if ((await _sahaService.ListeleAsync()).Count > 0) return true;
        IlkSahayiEklet();
        return false;
    }
}
