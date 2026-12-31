using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.Configuration;

namespace HaliSaha.UI.Forms;

/// <summary>Süper adminin ayarları: Gemini anahtarı, veritabanı yedeği, şifre ve görünüm.</summary>
public class SistemAyarlariForm : SayfaForm
{
    private readonly IConfiguration _configuration;
    private readonly TextEdit _txtAnahtar = new();
    private readonly Rozet _geminiDurum = new();
    private readonly Etiket _lblAnahtar = UiChrome.Yazi("", 10f, Tema.OnCardMuted, 28);
    private readonly Etiket _lblYedek = UiChrome.Yazi("", 10f, Tema.OnCardMuted, 52);
    private readonly SimpleButton _btnYedek;

    public SistemAyarlariForm(IConfiguration configuration, IAuthService auth)
    {
        _configuration = configuration;
        _txtAnahtar.Properties.UseSystemPasswordChar = true;
        _txtAnahtar.Properties.NullValuePrompt = "Yeni anahtarı buraya yapıştırın";
        _btnYedek = UiChrome.Dugme("Şimdi Yedek Al", DugmeTuru.Ikincil, async () => await Calistir(YedekAlAsync, _btnYedek), Simge.Kaydet);
        var btnAnahtar = UiChrome.Dugme("Anahtarı Kaydet", DugmeTuru.Ikincil, AnahtarKaydet, Simge.Anahtar);

        var gemini = new Kart("Yapay Zekâ (Gemini)", _geminiDurum).Diz(
            _lblAnahtar, UiChrome.Alan("API anahtarı", _txtAnahtar), new EsnekBosluk(6), UiChrome.Sagda(btnAnahtar));
        var yedek = new Kart("Yedekleme").Diz(_lblYedek, new EsnekBosluk(6), UiChrome.Sagda(_btnYedek));
        Controls.Add(UiChrome.Yan(14,
            (0, UiChrome.Sutun(gemini, yedek)),
            (0, UiChrome.Sutun(new SifreKarti(auth, Bildir), new GorunumKarti(Bildir)))));
        Load += (_, _) => Yukle();
    }

    private void Yukle()
    {
        var anahtar = SistemAyarlariStore.GeminiAnahtariOku(_configuration);
        var var = !string.IsNullOrWhiteSpace(anahtar);
        _geminiDurum.Goster(var ? "Bağlı" : "Anahtar yok", var ? RozetTuru.Yesil : RozetTuru.Sari);
        _lblAnahtar.Text = var ? $"Kayıtlı anahtar: {SistemAyarlariStore.Maskele(anahtar)}" : "Anahtar girilmezse uygulama basit analiz gösterir.";
        var son = SistemAyarlariStore.Yukle().SonYedekZamani;
        _lblYedek.Text = (string.IsNullOrWhiteSpace(son) ? "Henüz yedek alınmadı." : $"Son yedek: {son}") +
                         "\nBütün halı sahaların kayıtları birlikte yedeklenir.";
    }

    private void AnahtarKaydet()
    {
        if (string.IsNullOrWhiteSpace(_txtAnahtar.Text))
        {
            XtraMessageBox.Show("Önce yeni anahtarı kutuya yapıştırın.", "Yapay Zekâ");
            return;
        }
        SistemAyarlariStore.GeminiAnahtariYaz(_txtAnahtar.Text);
        _txtAnahtar.Text = "";
        Yukle();
        Bildir("API anahtarı kaydedildi.");
    }

    private async Task YedekAlAsync()
    {
        var yol = await VeritabaniYedekleyici.YedekAlAsync(
            _configuration.GetConnectionString("Default")!, _configuration["Yedek:MysqldumpYolu"]);
        var ayar = SistemAyarlariStore.Yukle();
        ayar.SonYedekZamani = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        SistemAyarlariStore.Kaydet(ayar);
        Yukle();
        XtraMessageBox.Show($"Veritabanı yedeklendi:\n{yol}", "Yedekleme");
    }
}
