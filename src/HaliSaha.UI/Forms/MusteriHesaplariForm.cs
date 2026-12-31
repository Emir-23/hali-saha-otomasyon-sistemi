using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Süper admin: bütün müşteri hesapları; şifre belirleme ve hesabı kapatma.</summary>
public class MusteriHesaplariForm : SayfaForm
{
    private readonly IMusteriService _service;
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly Etiket _ad = UiChrome.Yazi("", 15f, boy: 34, kalin: true), _bilgi = UiChrome.Yazi("", 10.5f, Tema.OnCardMuted, 118);
    private readonly TextEdit _txtSifre = new();
    private readonly SimpleButton _btnSifre, _btnDurum;
    private readonly Kart _kart;
    private List<MusteriOzeti> _liste = [];
    private MusteriOzeti? _secili;

    public MusteriHesaplariForm(IMusteriService service)
    {
        _service = service;
        (_grid, _view) = DxGrid.Olustur("Henüz müşteri hesabı yok.", Simge.Kisiler);
        _txtSifre.Properties.NullValuePrompt = "En az 6 karakter";
        _btnSifre = UiChrome.Dugme("Şifreyi Kaydet", DugmeTuru.Ana, async () => await Calistir(SifreKaydetAsync, _btnSifre), Simge.Anahtar);
        _btnSifre.Height = 50.Px();
        _btnDurum = UiChrome.Dugme("Hesabı Kapat", DugmeTuru.Tehlike, async () => await Calistir(DurumDegistirAsync));
        _btnDurum.Height = 50.Px();

        _kart = new Kart("Müşteri Hesabı").Diz(_ad, _bilgi, UiChrome.Bosluk(6),
            UiChrome.Alan("Şifresini unutan müşteriye yeni şifre", _txtSifre), UiChrome.Bosluk(6), _btnSifre, UiChrome.Bosluk(8), _btnDurum);
        _kart.Visible = false;
        Controls.Add(UiChrome.Yan(14,
            (0, DxGrid.Sigan(new Kart("Müşteri Hesapları", DxGrid.Arama(_grid, "İsim, telefon veya halı saha ara")), _grid)),
            (410, UiChrome.Sutun(_kart))));

        _view.RowClick += (_, _) => Goster(DxGrid.SeciliId(_view));
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private async Task YukleAsync()
    {
        _liste = await _service.HesaplarAsync();
        var secili = _secili?.Id;
        DxGrid.Bind(_grid, _liste.Select(x => new
        {
            x.Id,
            Musteri = x.AdSoyad,
            x.Telefon,
            HaliSahalar = x.HaliSahalar.Count == 0 ? "Henüz oynamadı" : string.Join(", ", x.HaliSahalar),
            Mac = x.MacSayisi,
            Durum = x.Aktif ? "Açık" : "Kapalı"
        }).ToList(), secimsiz: false, "Mac", "HaliSahalar");
        if (secili is { } id && _view.LocateByValue("Id", id) is >= 0 and var satir) _view.FocusedRowHandle = satir;
        Goster(DxGrid.SeciliId(_view));
    }

    private void Goster(int? id)
    {
        _secili = _liste.FirstOrDefault(x => x.Id == id);
        _kart.Visible = _secili is not null;
        if (_secili is not { } x) return;
        _ad.Text = x.AdSoyad;
        _bilgi.Text = $"{x.Telefon}\n{(string.IsNullOrEmpty(x.TakimAdi) ? "Takım yazılmamış" : x.TakimAdi)}\n{x.MacSayisi} maç\nKayıt: {x.KayitTarihi.ToString("d MMMM yyyy", Metin.Tr)}";
        _txtSifre.Text = "";
        _btnDurum.Text = x.Aktif ? "Hesabı Kapat" : "Hesabı Aç";
    }

    private async Task SifreKaydetAsync()
    {
        if (_secili is not { } x) return;
        await _service.SifreBelirleAsync(x.Id, _txtSifre.Text);
        _txtSifre.Text = "";
        Bildir($"{x.AdSoyad} artık yeni şifresiyle giriş yapabilir.");
    }

    private async Task DurumDegistirAsync()
    {
        if (_secili is not { } x) return;
        if (x.Aktif && !UiHelpers.Onayla($"{x.AdSoyad} hesabı kapatılsın mı? Giriş yapamaz ve rezervasyon alamaz. Geçmiş kayıtları silinmez.", "Hesabı Kapat"))
            return;
        await _service.HesapDurumuAsync(x.Id, !x.Aktif);
        await YukleAsync();
        Bildir(x.Aktif ? $"{x.AdSoyad} hesabı kapatıldı." : $"{x.AdSoyad} hesabı açıldı.");
    }
}
