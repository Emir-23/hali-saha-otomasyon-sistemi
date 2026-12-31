using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşterinin kendi bilgileri ve kısa maç özeti.</summary>
public class MusteriProfilForm : SayfaForm
{
    private readonly IMusteriService _musteriService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly TextEdit _txtAd = new(), _txtTelefon = new(), _txtTakim = new(), _txtEmail = new();
    private readonly BilgiKarti _mac = new("Oynanan maç", Simge.Takvim), _saha = new("En çok oynanan saha", Simge.Saha), _uyelik = new("Üyelik başlangıcı", Simge.Kisi);
    private readonly SimpleButton _btnKaydet;

    public MusteriProfilForm(IMusteriService musteriService, IRezervasyonService rezervasyonService)
    {
        _musteriService = musteriService;
        _rezervasyonService = rezervasyonService;
        _btnKaydet = UiChrome.Dugme("Bilgilerimi Kaydet", DugmeTuru.Ana, async () => await Calistir(KaydetAsync, _btnKaydet), Simge.Onay);
        _btnKaydet.Height = 50.Px();
        var form = new Kart("Bilgilerim").Diz(
            UiChrome.Yan(18, (0, UiChrome.Alan("Ad soyad", _txtAd)), (0, UiChrome.Alan("Cep telefonu", _txtTelefon))),
            UiChrome.Yan(18, (0, UiChrome.Alan("Takım adı (isteğe bağlı)", _txtTakim)), (0, UiChrome.Alan("E-posta (isteğe bağlı)", _txtEmail))),
            UiChrome.Bosluk(8), UiChrome.Sagda(_btnKaydet));
        Controls.Add(UiChrome.Alt(14,
            (146, UiChrome.Yan(14, (0, _mac), (0, _saha), (0, _uyelik))),
            (0, UiChrome.Sutun(form))));
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private async Task YukleAsync()
    {
        if (await _musteriService.GetirAsync(Oturum.AktifMusteri!.Id) is not { } m) return;
        _txtAd.Text = m.AdSoyad;
        _txtTelefon.Text = m.Telefon;
        _txtTakim.Text = m.TakimAdi ?? "";
        _txtEmail.Text = m.Email ?? "";

        var maclar = (await _rezervasyonService.MusteriyeGoreListeleAsync(m.Id)).Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        _mac.Goster($"{maclar.Count(x => x.Oynandi)}");
        var enCok = maclar.GroupBy(x => x.SahaId).MaxBy(g => g.Count())?.First().Saha;
        _saha.Goster(enCok?.Ad ?? "Henüz yok", enCok?.Isletme.Ad ?? "");
        _uyelik.Goster(m.OlusturmaTarihi.ToString("d MMMM yyyy", Metin.Tr));
    }

    private async Task KaydetAsync()
    {
        var m = await _musteriService.GetirAsync(Oturum.AktifMusteri!.Id) ?? throw new BusinessException("Hesap bulunamadı.");
        m.AdSoyad = _txtAd.Text.Trim();
        m.Telefon = _txtTelefon.Text.Trim();
        m.TakimAdi = string.IsNullOrWhiteSpace(_txtTakim.Text) ? null : _txtTakim.Text.Trim();
        m.Email = string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim();
        await _musteriService.GuncelleAsync(m);
        Oturum.BaslatMusteri(m);
        Bildir("Bilgileriniz kaydedildi.");
    }
}
