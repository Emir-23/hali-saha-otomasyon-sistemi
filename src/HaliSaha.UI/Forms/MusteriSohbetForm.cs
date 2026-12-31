using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşteri boş saat, fiyat, ürün ve kendi maçlarını sorar; rezervasyonu kendisi yapar.</summary>
public class MusteriSohbetForm : SohbetForm
{
    public MusteriSohbetForm(ISohbetService sohbetService, IGeminiAiService gemini)
        : base(sohbetService, $"Merhaba {Oturum.AktifMusteri?.AdSoyad.Split(' ')[0]}, ne öğrenmek istersiniz?",
            gemini.YapilandirilmisMi
                ? "Boş saatleri, fiyatları ve maçlarınızı sorun. Adınız ve telefonunuz yapay zekâya gönderilmez."
                : "Yapay zekâ şu anda kapalı. Bir soru yazarsanız bugünün boş saatlerini gösterebilirim.",
            "Yapay zekâ yanılabilir. Kesin fiyat Rezervasyon Yap sayfasında yazar.",
            [
                new("Bugün nerede boş saat var?", "Bütün halı sahalar, saat ve fiyatlarıyla", Simge.Saat),
                new("Cumartesi en ucuz neresi?", "En uygun gündüz ve akşam saatleri", Simge.Lira),
                new("Sıradaki maçım ne zaman?", "Günü, sahası ve ödenecek tutarı", Simge.Takvim),
                new("Yelek kiralayabilir miyim?", "Ürünler ve fiyatları", Simge.Sepet)
            ])
    {
    }

    /// <summary>Cevapta fiyatlı bir saat varsa rezervasyon sayfası adı geçmese de önerilir.</summary>
    protected override IEnumerable<Sayfa> OnerilenSayfalar(string cevap)
    {
        var sayfalar = base.OnerilenSayfalar(cevap).ToList();
        if (sayfalar.All(x => x.Anahtar != "rezerve") && Kabuk is not null && SohbetCevabi.Ayir(cevap).Any(x => x.Saatler.Any(s => s.Fiyat != "")))
            sayfalar.Insert(0, Kabuk.SayfaGetir("rezerve"));
        return sayfalar;
    }
}
