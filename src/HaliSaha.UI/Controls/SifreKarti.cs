using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Giriş yapan kullanıcının kendi şifresini değiştirdiği kart.</summary>
public class SifreKarti : Kart
{
    private readonly TextEdit _mevcut = new(), _yeni = new();
    private readonly SimpleButton _btn;

    public SifreKarti(IAuthService auth, Action<string> bildir) : base("Şifremi Değiştir")
    {
        _mevcut.Properties.UseSystemPasswordChar = _yeni.Properties.UseSystemPasswordChar = true;
        _btn = UiChrome.Dugme("Şifreyi Değiştir", DugmeTuru.Ikincil, async () => await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            await auth.SifreDegistirAsync(Oturum.AktifKullanici!.Id, _mevcut.Text, _yeni.Text);
            _mevcut.Text = _yeni.Text = "";
            bildir("Şifreniz değiştirildi.");
        }, _btn), Simge.Anahtar);
        Diz(UiChrome.Alan("Şu anki şifre", _mevcut), UiChrome.Alan("Yeni şifre (en az 6 karakter)", _yeni), new EsnekBosluk(6), UiChrome.Sagda(_btn));
    }
}
