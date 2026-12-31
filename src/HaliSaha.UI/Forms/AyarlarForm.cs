using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Halı saha sahibinin ayarları: işletme bilgileri, yoğun saat zammı, şifre ve görünüm.</summary>
public class AyarlarForm : SayfaForm
{
    private readonly IIsletmeService _isletmeService;
    private readonly TextEdit _txtAd = new(), _txtAdres = new(), _txtTelefon = new();
    private readonly CheckEdit _chkYogun = new() { Text = "Yoğun saat zammı: 18:00 sonrası +%10, hafta sonu +%15" };
    private readonly SimpleButton _btnKaydet;

    public AyarlarForm(IIsletmeService isletmeService, IAuthService auth)
    {
        _isletmeService = isletmeService;
        _txtTelefon.Properties.NullValuePrompt = "0424 111 22 33";
        _btnKaydet = UiChrome.Dugme("Bilgileri Kaydet", DugmeTuru.Ana, async () => await Calistir(KaydetAsync, _btnKaydet), Simge.Onay);

        var bilgiler = new Kart("Halı Saha Bilgileri").Diz(
            UiChrome.Alan("Halı saha adı", _txtAd),
            UiChrome.Alan("Adres (müşteriler halı saha seçerken görür)", _txtAdres),
            UiChrome.Alan("Telefon", _txtTelefon),
            _chkYogun, UiChrome.Yazi("Açıkken yeni rezervasyonların fiyatına kendiliğinden eklenir. Saatlik ücret ve çalışma saatleri Sahalar sayfasındadır.", 10f, Tema.OnCardMuted, 48),
            new EsnekBosluk(12), UiChrome.Sagda(_btnKaydet));
        Controls.Add(UiChrome.Yan(14,
            (0, UiChrome.Sutun(bilgiler)),
            (0, UiChrome.Sutun(new SifreKarti(auth, Bildir), new GorunumKarti(Bildir)))));
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private async Task YukleAsync()
    {
        if (await _isletmeService.GetirAsync(Oturum.AktifKullanici!.IsletmeId!.Value) is not { } isletme) return;
        (_txtAd.Text, _txtAdres.Text, _txtTelefon.Text) = (isletme.Ad, isletme.Adres ?? "", isletme.Telefon ?? "");
        _chkYogun.Checked = isletme.YogunSaatZammi;
    }

    private async Task KaydetAsync()
    {
        var isletme = await _isletmeService.GetirAsync(Oturum.AktifKullanici!.IsletmeId!.Value) ?? throw new BusinessException("Halı saha bulunamadı.");
        isletme.Ad = _txtAd.Text.Trim();
        isletme.Adres = string.IsNullOrWhiteSpace(_txtAdres.Text) ? null : _txtAdres.Text.Trim();
        isletme.Telefon = string.IsNullOrWhiteSpace(_txtTelefon.Text) ? null : _txtTelefon.Text.Trim();
        isletme.YogunSaatZammi = _chkYogun.Checked;
        await _isletmeService.GuncelleAsync(isletme);
        Oturum.AktifKullanici!.Isletme!.Ad = isletme.Ad;
        Kabuk?.IsletmeAdiYaz(isletme.Ad);
        Bildir("Bilgiler kaydedildi.");
    }
}
