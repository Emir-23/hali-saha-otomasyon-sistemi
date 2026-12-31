using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>
/// Süper adminin ana sayfası: bütün halı sahaların bugünü ve son 30 günü.
/// Takvim ayı yerine son 30 gün gösterilir; yoksa ayın ilk günlerinde sayfa boş görünür.
/// </summary>
public class GenelDurumForm : SayfaForm
{
    private readonly IIsletmeService _service;
    private readonly IMusteriService _musteriService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IKasaService _kasaService;

    private readonly BilgiKarti _odeme = new("Son 30 günde alınan ödeme", Simge.Lira, vurgulu: true), _mac = new("Son 30 günde maç", Simge.Takvim), _acik, _musteri;
    private readonly SutunGrafik _gunluk = new("{V:N0} ₺", "Son 30 günde ödeme alınmadı.");
    private readonly MaddeListesi _bugun = new();
    private readonly BosDurum _macYok = new(Simge.Takvim, "Bugün maç yok.") { Visible = false };
    private readonly DolulukListesi _pay = new(aciklamaSagda: true) { Dock = DockStyle.Top };
    private readonly Kart _tabloKart = new("Halı Sahalar"), _payKart = new("Halı Sahalara Göre Ödeme");
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly TableLayoutPanel _duzen;

    public GenelDurumForm(IIsletmeService service, IMusteriService musteriService, IRezervasyonService rezervasyonService, IKasaService kasaService)
    {
        _service = service;
        _musteriService = musteriService;
        _rezervasyonService = rezervasyonService;
        _kasaService = kasaService;
        _acik = new BilgiKarti("Açık halı saha", Simge.Saha, () => Git("isletme"));
        _musteri = new BilgiKarti("Müşteri hesabı", Simge.Kisiler, () => Git("hesaplar"));
        (_grid, _view) = DxGrid.Olustur("Henüz halı saha yok.", Simge.Saha);
        _view.RowClick += (_, _) => Git("isletme", DxGrid.SeciliId(_view));
        _tabloKart.Controls.Add(_grid);
        var kaydirma = new KaydirmaliPanel();
        kaydirma.Controls.Add(_pay);
        _payKart.Controls.Add(kaydirma);
        var gunluk = new Kart("Günlere Göre Alınan Ödeme");
        gunluk.Controls.Add(_gunluk);
        var bugun = new Kart("Bugünün Maçları");
        bugun.Controls.Add(_bugun);
        bugun.Controls.Add(_macYok);

        _duzen = UiChrome.Alt(14,
            (146, UiChrome.Yan(14, (0, _odeme), (0, _mac), (0, _acik), (0, _musteri))),
            (0, UiChrome.Yan(14, (-64, gunluk), (-36, bugun))),
            (270, UiChrome.Yan(14, (-64, _tabloKart), (-36, _payKart))));
        _duzen.SizeChanged += (_, _) => AltSatiriSigdir();
        Controls.Add(_duzen);
        EnAzBoy(760);
        Load += async (_, _) =>
        {
            Ustte(UiChrome.Dugme("Yeni halı saha", DugmeTuru.Ana, () => Git("isletme"), Simge.Arti));
            await Calistir(YukleAsync);
        };
    }

    /// <summary>Tablo satırı halı saha sayısı kadar yer kaplar, kalan yer grafiğindir. Çok halı sahada tablo kendi içinde kayar.</summary>
    private void AltSatiriSigdir()
    {
        var icerik = Math.Max(_tabloKart.CerceveBoyu + DxGrid.Boy(_view), _payKart.CerceveBoyu + _pay.IcerikBoyu);
        UiChrome.SatirBoyu(_duzen, 2, Math.Min(icerik, _duzen.Height * 42 / 100));
    }

    private async Task YukleAsync()
    {
        var bugun = DateTime.Today;
        var bas = bugun.AddDays(-29);
        var liste = await _service.OzetlerAsync(bas, bugun);
        var maclar = (await _rezervasyonService.ListeleAsync(bugun)).Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        var gunler = (await _kasaService.ListeleAsync(bas, bugun)).Where(x => x.Tutar > 0).ToLookup(x => x.OdemeTarihi.Date, x => x.Tutar);
        var hesaplar = await _musteriService.HesaplarAsync();

        Baslik(maclar.Count == 0 ? "Bugün maç yok" : $"Bugün {maclar.Count} maç var", $"{bugun.ToString("d MMMM dddd", Metin.Tr)}, bütün halı sahalar");
        OzetleriGoster(liste, hesaplar, bas, gunler[bugun].Sum());
        _gunluk.Doldur(Enumerable.Range(0, 30).Select(i => bas.AddDays(i)).Select(g => (g.ToString("d MMM", Metin.Tr), (double)gunler[g].Sum())).ToList());
        MaclariGoster(maclar, liste.ToDictionary(x => x.IsletmeId, x => x.Ad));

        var toplam = liste.Sum(x => x.DonemOdeme);
        _pay.Goster(liste.OrderByDescending(x => x.DonemOdeme).Select(x => (x.Ad, toplam == 0 ? 0 : (double)(x.DonemOdeme * 100 / toplam), Metin.Para(x.DonemOdeme))));
        _pay.Height = _pay.IcerikBoyu;
        DxGrid.Bind(_grid, liste.Select(x => new
        {
            Id = x.IsletmeId,
            HaliSaha = x.Ad,
            Sahip = x.SahipAdSoyad,
            Sahalar = x.SahaSayisi,
            Musteriler = x.MusteriSayisi,
            Bugun = x.BugunMac,
            SonAy = x.DonemMac,
            Durum = x.Aktif ? "Açık" : "Kapalı"
        }).ToList(), secimsiz: true, "Musteriler", "Sahalar", "Bugun", "Sahip", "SonAy");
        AltSatiriSigdir();
    }

    private void OzetleriGoster(List<IsletmeOzeti> liste, List<MusteriOzeti> hesaplar, DateTime bas, decimal bugunAlinan)
    {
        var kapaliSaha = liste.Count(x => !x.Aktif);
        var (kapaliHesap, yeni) = (hesaplar.Count(x => !x.Aktif), hesaplar.Count(x => x.KayitTarihi >= bas));
        _odeme.Goster(Metin.Para(liste.Sum(x => x.DonemOdeme)), bugunAlinan == 0 ? "Bugün henüz ödeme alınmadı" : $"Bugün {Metin.Para(bugunAlinan)} alındı");
        _mac.Goster($"{liste.Sum(x => x.DonemMac)}", $"{liste.Sum(x => x.SahaSayisi)} sahada");
        _acik.Goster($"{liste.Count - kapaliSaha}", kapaliSaha == 0 ? "Hepsi hizmette" : $"{kapaliSaha} halı saha kapalı");
        _musteri.Goster($"{hesaplar.Count - kapaliHesap}", kapaliHesap > 0 ? $"{kapaliHesap} hesap kapalı" : yeni > 0 ? $"Son 30 günde {yeni} yeni kayıt" : "Bütün halı sahalarda");
    }

    /// <summary>Oynanan ve sıradaki maçlar üstte, bitenler altta durur.</summary>
    private void MaclariGoster(List<Rezervasyon> maclar, Dictionary<int, string> isletmeler)
    {
        _bugun.Visible = maclar.Count > 0;
        _macYok.Visible = maclar.Count == 0;
        _bugun.Goster(maclar.OrderBy(x => x.Oynandi).ThenBy(x => x.BaslangicSaati).Select(x =>
        {
            (string, RozetTuru)? durum = x.Oynandi ? ("Oynandı", RozetTuru.Gri) : x.BaslangicDateTime <= DateTime.Now ? ("Oynanıyor", RozetTuru.Yesil) : null;
            return new Madde(Metin.SaatAraligi(x.BaslangicSaati, x.BitisSaati), $"{isletmeler.GetValueOrDefault(x.Saha.IsletmeId)}, {x.Saha.Ad.Replace(' ', '\u00A0')}",
                Simge.Saat, x.Oynandi ? RozetTuru.Gri : RozetTuru.Yesil, Rozet: durum);
        }));
    }
}
