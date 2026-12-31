using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Bu bilgisayardaki tablo sıklığı; seçince hemen uygulanır.</summary>
public class GorunumKarti : Kart
{
    public GorunumKarti(Action<string> bildir) : base("Görünüm")
    {
        var secim = new SecimCubugu<string>([("Geniş satırlar", "Rahat"), ("Sık satırlar", "Yoğun")], esit: true);
        secim.Sec(SistemAyarlariStore.Yukle().Yogunluk == "Yoğun" ? "Yoğun" : "Rahat", bildir: false);
        secim.Secildi += yogunluk =>
        {
            var ayar = SistemAyarlariStore.Yukle();
            ayar.Yogunluk = yogunluk;
            SistemAyarlariStore.Kaydet(ayar);
            Tema.YogunlukUygula(yogunluk == "Yoğun");
            bildir("Tablo görünümü kaydedildi.");
        };
        Diz(UiChrome.Alan("Tablolar (sık satırlarda ekrana daha çok kayıt sığar)", secim));
    }
}
