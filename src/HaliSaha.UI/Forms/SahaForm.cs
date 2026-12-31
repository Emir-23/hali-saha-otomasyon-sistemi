using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Sahalar: solda saha kartları, sağda ekleme/düzenleme formu.</summary>
public class SahaForm : SayfaForm
{
    private readonly ISahaService _service;
    private readonly KartDizisi _kartlar = new(270, 480, 360, 12, enCokEsneme: 1.7f);
    private readonly Kart _form;
    private readonly TextEdit _txtAd = new();
    private readonly SpinEdit _numUcret = new();
    private readonly SaatKutusu _cmbAcilis = new(), _cmbKapanis = new();
    private readonly MemoEdit _txtAciklama = new();
    private readonly SimpleButton _btnKaydet, _btnDurum, _btnYeni;
    private readonly Etiket _ipucu = UiChrome.Yazi("Kaydettiğiniz saha müşterilerin rezervasyon sayfasında hemen görünür.", 10f, Tema.OnCardMuted, 50);
    private List<Saha> _sahalar = [];
    private Saha? _secili;

    public SahaForm(ISahaService service)
    {
        _service = service;
        _numUcret.Properties.MaxValue = 100_000;
        _numUcret.Properties.IsFloatValue = true;
        _numUcret.Properties.EditMask = "n2";
        _numUcret.Properties.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _cmbAcilis.Doldur(TimeSpan.Zero, TimeSpan.FromHours(23));
        _cmbKapanis.Doldur(TimeSpan.FromHours(1), TimeSpan.FromHours(24));
        _txtAciklama.Properties.NullValuePrompt = "Örn. 7v7, sentetik çim, aydınlatmalı";

        _btnKaydet = UiChrome.Dugme("Kaydet", DugmeTuru.Ana, async () => await Calistir(KaydetAsync, _btnKaydet), Simge.Onay);
        _btnKaydet.Height = 50.Px();
        _btnDurum = UiChrome.Dugme("Kullanıma Kapat", DugmeTuru.Tehlike, async () => await DurumDegistirAsync());
        _btnDurum.Height = 50.Px();

        _btnYeni = UiChrome.Dugme("Yeni Saha", DugmeTuru.Sade, FormuTemizle, Simge.Arti);
        _form = new Kart("Yeni Saha", _btnYeni).Diz(
            UiChrome.Alan("Saha adı", _txtAd), UiChrome.Alan("Saatlik ücret (₺)", _numUcret),
            UiChrome.Yan(12, (0, UiChrome.Alan("Açılış", _cmbAcilis)), (0, UiChrome.Alan("Kapanış", _cmbKapanis))),
            UiChrome.Alan("Açıklama", _txtAciklama, 72),
            UiChrome.Bosluk(6), _btnKaydet, UiChrome.Bosluk(8), _btnDurum, _ipucu); // İkisinden biri görünür; formun boyu sabit kaldığı için saha kartları oynamaz
        Controls.Add(UiChrome.Yan(14, (0, _kartlar), (410, UiChrome.Sutun(_form))));

        Load += async (_, _) => await Calistir(YukleAsync);
        FormuTemizle();
    }

    private async Task YukleAsync()
    {
        _sahalar = await _service.ListeleAsync(false);
        _kartlar.Goster(_sahalar.Select(s => new SahaKarti(s, ayrintili: true, () => FormuDoldur(s))));
    }

    private void FormuDoldur(Saha s)
    {
        _secili = s;
        Isaretle();
        _form.Baslik("Sahayı Düzenle");
        _txtAd.Text = s.Ad;
        _numUcret.Value = s.SaatlikUcret;
        _cmbAcilis.Saat = s.AcilisSaati;
        _cmbKapanis.Saat = s.KapanisSaati;
        _txtAciklama.Text = s.Aciklama ?? "";
        _btnDurum.Text = s.Aktif ? "Kullanıma Kapat" : "Kullanıma Aç";
        _btnDurum.Visible = _btnYeni.Visible = true;
        _ipucu.Visible = false;
    }

    private void Isaretle()
    {
        foreach (var kart in _kartlar.Controls.OfType<SahaKarti>()) kart.Isaretle(kart.SahaId == _secili?.Id);
    }

    private void FormuTemizle()
    {
        _secili = null;
        _form.Baslik("Yeni Saha");
        _txtAd.Text = _txtAciklama.Text = "";
        _numUcret.Value = 0;
        _cmbAcilis.Saat = TimeSpan.FromHours(9);
        _cmbKapanis.Saat = TimeSpan.FromHours(23);
        _btnDurum.Visible = _btnYeni.Visible = false;
        _ipucu.Visible = true;
        Isaretle();
        _txtAd.Focus();
    }

    private async Task KaydetAsync()
    {
        var s = _secili is null ? new Saha() : await _service.GetirAsync(_secili.Id) ?? throw new BusinessException("Saha bulunamadı.");
        s.Ad = _txtAd.Text.Trim();
        s.SaatlikUcret = _numUcret.Value;
        s.AcilisSaati = _cmbAcilis.Saat ?? s.AcilisSaati;
        s.KapanisSaati = _cmbKapanis.Saat ?? s.KapanisSaati;
        s.Aciklama = _txtAciklama.Text.Trim();
        if (_secili is null) await _service.EkleAsync(s);
        else await _service.GuncelleAsync(s);
        await YukleAsync();
        FormuTemizle();
        Bildir($"{s.Ad} kaydedildi.");
    }

    private async Task DurumDegistirAsync()
    {
        if (_secili is not { } secili) return;
        if (secili.Aktif && !UiHelpers.Onayla($"{secili.Ad} yeni rezervasyonlara kapatılsın mı? Mevcut rezervasyonlar silinmez.", "Saha"))
            return;
        await Calistir(async () =>
        {
            var s = await _service.GetirAsync(secili.Id) ?? throw new BusinessException("Saha bulunamadı.");
            s.Aktif = !s.Aktif;
            await _service.GuncelleAsync(s);
            await YukleAsync();
            FormuTemizle();
            Bildir(s.Aktif ? $"{s.Ad} kullanıma açıldı." : $"{s.Ad} kullanıma kapatıldı.");
        });
    }
}
