using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Giriş ekranı. Süper admin ve halı saha sahibi aynı formdan girer; yetki hesaptan belirlenir. Müşteri buradan kayıt da olabilir.</summary>
public class LoginForm : XtraForm
{
    private readonly IAuthService _auth;
    private readonly IMusteriService _musteriService;

    private readonly SecimCubugu<bool> _tur = new([("Yönetim Girişi", false), ("Müşteri Girişi", true)], esit: true) { Height = 50.Px() };
    private readonly TextEdit _txtKullanici = new(), _txtSifre = new();
    private readonly TextEdit _txtAd = new(), _txtTakim = new(), _txtTelefon = new(), _txtMusteriSifre = new();
    private readonly CheckEdit _chkGoster = new() { Text = "Şifreyi göster" };
    private readonly Etiket _baslik = UiChrome.Yazi("", 24f, Tema.OnSurface, 60, kalin: true);
    private readonly Panel _isletme, _musteri, _kayit;
    private readonly SimpleButton _btnGiris, _btnKayit;
    private bool _kayitModu;
    private readonly Panel _sag = new();

    public LoginForm(IAuthService auth, IMusteriService musteriService)
    {
        _auth = auth;
        _musteriService = musteriService;
        Text = "Halı Saha Otomasyon Sistemi – Giriş";
        Tema.FormuHazirla(this);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(1000.Px(), 700.Px());

        _txtSifre.Properties.UseSystemPasswordChar = _txtMusteriSifre.Properties.UseSystemPasswordChar = true;
        _txtTelefon.Properties.NullValuePrompt = "05XX XXX XX XX";
        _btnGiris = UiChrome.Dugme("Giriş Yap", DugmeTuru.Ana, async () => await Calistir());
        _btnGiris.Height = 54.Px();
        _btnKayit = UiChrome.Dugme("Hesabım yok, kayıt olmak istiyorum", DugmeTuru.Sade, () => ModDegistir(!_kayitModu));

        _isletme = Grup(UiChrome.Alan("Kullanıcı adı", _txtKullanici), UiChrome.Alan("Şifre", _txtSifre));
        _kayit = Grup(UiChrome.Alan("Ad soyad", _txtAd), UiChrome.Alan("Takım adı (isteğe bağlı)", _txtTakim));
        _musteri = Grup(_kayit, UiChrome.Alan("Telefon numarası", _txtTelefon), UiChrome.Alan("Şifre", _txtMusteriSifre));

        var form = Grup(_baslik, UiChrome.Bosluk(14), _tur, UiChrome.Bosluk(16), _isletme, _musteri, _chkGoster, UiChrome.Bosluk(10), _btnGiris, UiChrome.Bosluk(10), _btnKayit);
        _sag.Controls.Add(form);
        Controls.Add(UiChrome.Yan(0, (420, new TanitimPaneli()), (0, _sag)));

        AcceptButton = _btnGiris;
        _tur.Secildi += _ => ModDegistir(false);
        _chkGoster.CheckedChanged += (_, _) =>
            _txtSifre.Properties.UseSystemPasswordChar = _txtMusteriSifre.Properties.UseSystemPasswordChar = !_chkGoster.Checked;
        ModDegistir(false);
    }

    private static Panel Grup(params Control[] parcalar)
    {
        var p = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        Ekle(p, parcalar);
        return p;
    }

    private static void Ekle(Panel p, params Control[] parcalar)
    {
        foreach (var c in parcalar)
        {
            c.Dock = DockStyle.Top;
            p.Controls.Add(c);
            c.BringToFront();
        }
    }

    private void ModDegistir(bool kayit)
    {
        if (kayit) _txtTelefon.Text = _txtMusteriSifre.Text = "";
        _kayitModu = kayit;
        var musteri = _tur.Secili;
        _isletme.Visible = !musteri;
        _musteri.Visible = _btnKayit.Visible = musteri;
        _kayit.Visible = kayit;
        _sag.Padding = new Padding(68.Px(), (kayit ? 24 : 116).Px(), 68.Px(), 0); // Kayıt formu daha uzundur
        ActiveControl = !musteri ? _txtKullanici : kayit ? _txtAd : _txtTelefon;
        _baslik.Text = kayit ? "Hesap oluşturun" : "Hoş geldiniz";
        _btnGiris.Text = kayit ? "Hesap Oluştur" : "Giriş Yap";
        _btnKayit.Text = kayit ? "Hesabım var, giriş yapmak istiyorum" : "Hesabım yok, kayıt olmak istiyorum";
    }

    private Task Calistir() => UiHelpers.GuvenliCalistirAsync(async () =>
    {
        if (!_tur.Secili)
            Oturum.Baslat(await _auth.GirisYapAsync(_txtKullanici.Text.Trim(), _txtSifre.Text)
                          ?? throw new BusinessException("Kullanıcı adı veya şifre hatalı."));
        else if (_kayitModu)
            Oturum.BaslatMusteri(await _musteriService.KayitOlAsync(_txtAd.Text.Trim(), _txtTelefon.Text.Trim(), _txtMusteriSifre.Text, _txtTakim.Text.Trim()));
        else
            Oturum.BaslatMusteri(await _musteriService.GirisYapAsync(_txtTelefon.Text.Trim(), _txtMusteriSifre.Text)
                                 ?? throw new BusinessException("Telefon numarası veya şifre hatalı."));
        DialogResult = DialogResult.OK;
        Close();
    }, _btnGiris);
}
