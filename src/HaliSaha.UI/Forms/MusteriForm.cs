using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>
/// Halı sahada oynayan müşteriler. Sahip müşteri eklemez: müşteri kendisi kayıt olur veya telefonla yer ayırtır,
/// listeye rezervasyonuyla girer. Sahip yalnızca kendi notunu yazar.
/// </summary>
public class MusteriForm : SayfaForm
{
    private readonly IMusteriService _service;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly Etiket _ad = UiChrome.Yazi("", 15f, boy: 34, kalin: true), _bilgi = UiChrome.Yazi("", 10.5f, Tema.OnCardMuted, 142);
    private readonly TextEdit _txtAd = new(), _txtTel = new();
    private readonly MemoEdit _txtNot = new();
    private readonly Panel _adAlani, _telAlani;
    private readonly SimpleButton _btnKaydet, _btnCikar;
    private readonly Kart _kart;
    private List<Musteri> _musteriler = [];
    private Musteri? _secili;

    public MusteriForm(IMusteriService service, IRezervasyonService rezervasyonService)
    {
        _service = service;
        _rezervasyonService = rezervasyonService;
        (_grid, _view) = DxGrid.Olustur("Henüz müşteri yok. Rezervasyon yapan müşteri buraya kendiliğinden gelir.", Simge.Kisiler);
        _txtNot.Properties.NullValuePrompt = "Örn. Salı akşamları düzenli oynuyor";
        _btnKaydet = UiChrome.Dugme("Kaydet", DugmeTuru.Ana, async () => await Calistir(KaydetAsync, _btnKaydet), Simge.Onay);
        _btnKaydet.Height = 50.Px();
        _btnCikar = UiChrome.Dugme("Listemden Çıkar", DugmeTuru.Tehlike, async () => await Calistir(CikarAsync), Simge.Sil);
        _btnCikar.Height = 50.Px();
        _adAlani = UiChrome.Alan("Ad soyad", _txtAd);
        _telAlani = UiChrome.Alan("Cep telefonu", _txtTel);

        _kart = new Kart("Müşteri").Diz(_ad, _bilgi, _adAlani, _telAlani,
            UiChrome.Alan("Notunuz (müşteri görmez)", _txtNot, 72),
            UiChrome.Bosluk(6), _btnKaydet, UiChrome.Bosluk(8), _btnCikar);
        _kart.Visible = false;
        Controls.Add(UiChrome.Yan(14,
            (0, DxGrid.Sigan(new Kart("Müşteriler", DxGrid.Arama(_grid, "İsim, telefon veya takım ara")), _grid)),
            (410, UiChrome.Sutun(_kart))));

        _view.RowClick += async (_, _) => await Calistir(() => GosterAsync(DxGrid.SeciliId(_view)));
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private async Task YukleAsync()
    {
        var secili = _secili?.Id;
        _musteriler = await _service.ListeleAsync();
        DxGrid.Bind(_grid, _musteriler.Select(m => new
        {
            m.Id,
            Musteri = m.AdSoyad,
            m.Telefon,
            Takim = m.TakimAdi ?? "",
            Not = Not(m)
        }).ToList(), secimsiz: false);
        if (secili is { } id && _view.LocateByValue("Id", id) is >= 0 and var satir) _view.FocusedRowHandle = satir;
        await GosterAsync(DxGrid.SeciliId(_view));
    }

    private static string Not(Musteri m) => m.Isletmeler.FirstOrDefault()?.Notlar ?? "";

    private async Task GosterAsync(int? id)
    {
        _secili = _musteriler.FirstOrDefault(x => x.Id == id);
        if (_secili is not { } m)
        {
            _kart.Visible = false;
            return;
        }

        var maclar = (await _rezervasyonService.MusteriyeGoreListeleAsync(m.Id)).Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        var son = maclar.Where(x => x.BaslangicDateTime <= DateTime.Now).MaxBy(x => x.BaslangicDateTime);
        var borc = maclar.Where(x => x.BaslangicDateTime <= DateTime.Now).Sum(x => x.KalanTutar);
        var hesabiVar = m.SifreHash is not null;
        _ad.Text = m.AdSoyad;
        _bilgi.Text = string.Join('\n',
            m.Telefon,
            string.IsNullOrEmpty(m.TakimAdi) ? "Takım yazılmamış" : m.TakimAdi,
            $"{maclar.Count} rezervasyon" + (son is null ? "" : $", son maç {son.Tarih.ToString("d MMMM", Metin.Tr)}"),
            borc > 0 ? $"Ödenmemiş: {Metin.Para(borc)}" : "Borcu yok",
            hesabiVar ? "Kendi hesabı var" : "Hesabı yok, telefonla yer ayırttı");
        // Hesabı olmayan kişinin adı ve numarası rezervasyonda elle yazılmıştır; yanlışsa buradan düzeltilir.
        _adAlani.Visible = _telAlani.Visible = !hesabiVar;
        _btnKaydet.Text = hesabiVar ? "Notu Kaydet" : "Kaydet";
        (_txtAd.Text, _txtTel.Text, _txtNot.Text) = (m.AdSoyad, m.Telefon, Not(m));
        _kart.Visible = true;
    }

    private async Task KaydetAsync()
    {
        if (_secili is not { } secili) return;
        if (secili.SifreHash is null)
        {
            var m = await _service.GetirAsync(secili.Id) ?? throw new BusinessException("Müşteri bulunamadı.");
            (m.AdSoyad, m.Telefon) = (_txtAd.Text.Trim(), _txtTel.Text);
            await _service.GuncelleAsync(m);
        }
        await _service.NotKaydetAsync(secili.Id, _txtNot.Text);
        await YukleAsync();
        Bildir("Kaydedildi.");
    }

    private async Task CikarAsync()
    {
        if (_secili is not { } m) return;
        if (!UiHelpers.Onayla($"{m.AdSoyad} müşteri listenizden çıkarılsın mı? Geçmiş kayıtları raporlarda korunur, yeniden rezervasyon yaparsa listeye döner.", "Müşteriler")) return;
        await _service.ListedenCikarAsync(m.Id);
        await YukleAsync();
        Bildir($"{m.AdSoyad} listenizden çıkarıldı.");
    }
}
