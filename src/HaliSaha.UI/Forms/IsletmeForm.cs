using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Süper admin: solda halı sahalar, sağda halı saha ve sahibinin hesap formu.</summary>
public class IsletmeForm : SayfaForm
{
    private readonly IIsletmeService _service;
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly Kart _form = new("Yeni Halı Saha");
    private readonly TextEdit _txtAd = new(), _txtAdres = new(), _txtTelefon = new(), _txtSahip = new(), _txtKullanici = new(), _txtSifre = new();
    private readonly SimpleButton _btnKaydet, _btnDurum;
    private List<IsletmeOzeti> _liste = [];
    private IsletmeOzeti? _secili;

    public IsletmeForm(IIsletmeService service)
    {
        _service = service;
        (_grid, _view) = DxGrid.Olustur("Henüz halı saha yok.", Simge.Saha);
        _txtTelefon.Properties.NullValuePrompt = "0424 111 22 33";
        _btnKaydet = UiChrome.Dugme("Kaydet", DugmeTuru.Ana, async () => await Calistir(KaydetAsync, _btnKaydet), Simge.Onay);
        _btnKaydet.Height = 50.Px();
        _btnDurum = UiChrome.Dugme("Halı Sahayı Kapat", DugmeTuru.Tehlike, async () => await Calistir(DurumDegistirAsync));
        _btnDurum.Height = 50.Px();

        var liste = new Kart("Halı Sahalar", UiChrome.Dugme("Yeni Halı Saha", DugmeTuru.Sade, FormuTemizle, Simge.Arti),
            DxGrid.Arama(_grid, "Halı saha veya sahip ara"));
        _form.Diz(
            UiChrome.Alan("Halı saha adı", _txtAd), UiChrome.Alan("Adres (isteğe bağlı)", _txtAdres),
            UiChrome.Alan("Telefon (isteğe bağlı)", _txtTelefon),
            UiChrome.Alan("Sahibinin adı soyadı", _txtSahip),
            UiChrome.Yan(12, (0, UiChrome.Alan("Kullanıcı adı", _txtKullanici)), (0, UiChrome.Alan("Şifre", _txtSifre))),
            UiChrome.Bosluk(6), _btnKaydet, UiChrome.Bosluk(8), _btnDurum);
        Controls.Add(UiChrome.Yan(14, (0, DxGrid.Sigan(liste, _grid)), (430, UiChrome.Sutun(_form))));

        _view.RowClick += (_, _) => FormuDoldur(DxGrid.SeciliId(_view));
        Load += async (_, _) => await Calistir(async () =>
        {
            await YukleAsync();
            if (Parametre is int id) FormuDoldur(id);
        });
        FormuTemizle();
    }

    private async Task YukleAsync()
    {
        var (bas, bit) = Donem.BuAy.Aralik();
        _liste = await _service.OzetlerAsync(bas, bit);
        DxGrid.Bind(_grid, _liste.Select(x => new
        {
            Id = x.IsletmeId,
            HaliSaha = x.Ad,
            Sahip = x.SahipAdSoyad,
            KullaniciAdi = x.KullaniciAdi,
            Telefon = x.Telefon ?? "",
            Sahalar = x.SahaSayisi,
            Musteriler = x.MusteriSayisi,
            Durum = x.Aktif ? "Açık" : "Kapalı"
        }).ToList(), secimsiz: true, "Telefon", "Musteriler", "KullaniciAdi", "Sahalar");
    }

    private void FormuDoldur(int? id)
    {
        if (_liste.FirstOrDefault(x => x.IsletmeId == id) is not { } x) return;
        _secili = x;
        _form.Baslik("Halı Sahayı Düzenle");
        (_txtAd.Text, _txtAdres.Text, _txtTelefon.Text) = (x.Ad, x.Adres ?? "", x.Telefon ?? "");
        (_txtSahip.Text, _txtKullanici.Text, _txtSifre.Text) = (x.SahipAdSoyad, x.KullaniciAdi, "");
        _txtSifre.Properties.NullValuePrompt = "Değişmeyecekse boş";
        _btnDurum.Text = x.Aktif ? "Halı Sahayı Kapat" : "Halı Sahayı Aç";
        _btnDurum.Visible = true;
    }

    private void FormuTemizle()
    {
        _secili = null;
        _form.Baslik("Yeni Halı Saha");
        foreach (var kutu in new[] { _txtAd, _txtAdres, _txtTelefon, _txtSahip, _txtKullanici, _txtSifre }) kutu.Text = "";
        _txtSifre.Properties.NullValuePrompt = "En az 6 karakter";
        _btnDurum.Visible = false;
        DxGrid.SecimGoster(_view, false);
        _txtAd.Focus();
    }

    private async Task KaydetAsync()
    {
        var yeni = _secili is null;
        var isletme = await _service.KaydetAsync(new IsletmeBilgisi
        {
            IsletmeId = _secili?.IsletmeId, Ad = _txtAd.Text, Adres = _txtAdres.Text, Telefon = _txtTelefon.Text,
            SahipAdSoyad = _txtSahip.Text, KullaniciAdi = _txtKullanici.Text, Sifre = _txtSifre.Text
        });
        await YukleAsync();
        FormuTemizle();
        Bildir(yeni ? $"{isletme.Ad} eklendi. Sahibi giriş yapıp sahalarını ekleyebilir." : $"{isletme.Ad} kaydedildi.");
    }

    private async Task DurumDegistirAsync()
    {
        if (_secili is not { } x) return;
        var bekleyen = x.YaklasanMac > 0 ? $"\n\nBu halı sahada oynanmamış {x.YaklasanMac} rezervasyon var; silinmez, müşterilere haber verilmesi gerekir." : "";
        if (x.Aktif && !UiHelpers.Onayla($"{x.Ad} kapatılsın mı? Müşterilere görünmez, sahibi giriş yapamaz. Kayıtları silinmez.{bekleyen}", "Halı Sahayı Kapat"))
            return;
        await _service.DurumDegistirAsync(x.IsletmeId, !x.Aktif);
        await YukleAsync();
        FormuTemizle();
        Bildir(x.Aktif ? $"{x.Ad} kapatıldı." : $"{x.Ad} yeniden açıldı.");
    }
}
