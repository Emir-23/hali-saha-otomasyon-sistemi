using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Halı saha sahibinin ana sayfası: günün rakamları, sahaların bugünkü saatleri, önümüzdeki maçlar, bekleyen ödemeler, kasa ve stok uyarısı.</summary>
public class DashboardForm : SayfaForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IKasaService _kasaService;
    private readonly IUrunService _urunService;
    private readonly ISahaService _sahaService;

    private readonly GunSeridi _serit = new();
    private readonly Kart _seritKart, _stokKart = new();
    private readonly BilgiKarti _kasa, _bos, _hafta7, _borc;
    private readonly SiradakiMaclar _siradaki;
    private readonly OdemeListesi _borclular;
    private readonly HaftaCubuklari _hafta = new();
    private readonly MaddeListesi _stok = new();
    private readonly TableLayoutPanel _duzen;

    public DashboardForm(IRezervasyonService rezervasyonService, IKasaService kasaService, IUrunService urunService, ISahaService sahaService)
    {
        _rezervasyonService = rezervasyonService;
        _kasaService = kasaService;
        _urunService = urunService;
        _sahaService = sahaService;

        _kasa = new BilgiKarti("Bugün kasaya giren", Simge.Lira, () => Git("kasa"), vurgulu: true);
        _bos = new BilgiKarti("Bugün boş saat", Simge.Saat, () => Git("rezervasyon"));
        _hafta7 = new BilgiKarti("Önümüzdeki 7 gün", Simge.Takvim, () => Git("rezervasyon"));
        _borc = new BilgiKarti("Ödeme bekleyen", Simge.Kasa, () => Git("kasa"));
        _siradaki = new SiradakiMaclar(r => Git("rezervasyon", r.Id));
        _borclular = new OdemeListesi(r => Git("kasa", r.Id));
        var ipucu = UiChrome.Yazi("Boş saate tıklayınca yeni rezervasyon açılır", 10f, Tema.OnCardMuted);
        ipucu.Width = TextRenderer.MeasureText(ipucu.Text, ipucu.Font).Width + 8.Px();
        ipucu.TextAlign = ContentAlignment.MiddleRight;
        _seritKart = new Kart("Bugünün Saatleri", ipucu);
        _seritKart.Controls.Add(_serit);
        _serit.BringToFront();
        _serit.BosSecildi += (saha, saat) => Git("rezervasyon", (saha.Id, saat));
        _serit.DoluSecildi += r => Git("rezervasyon", r.Id);
        _stokKart.Padding = new Padding(28.Px(), 8.Px(), 28.Px(), 12.Px());
        _stokKart.Controls.Add(_stok);

        _duzen = UiChrome.Alt(14,
            (146, UiChrome.Yan(14, (0, _kasa), (0, _bos), (0, _hafta7), (0, _borc))),
            (300, _seritKart),
            (0, UiChrome.Yan(14, (0, Bolum("Sıradaki Maçlar", _siradaki)), (0, Bolum("Ödeme Bekleyenler", _borclular)), (0, Bolum("Son 7 Günde Kasaya Giren", _hafta)))),
            (90, _stokKart));
        UiChrome.SatirGizle(_duzen, 3);
        Controls.Add(_duzen);
        EnAzBoy(800);
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private static Kart Bolum(string baslik, Control icerik)
    {
        var kart = new Kart(baslik);
        kart.Controls.Add(icerik);
        return kart;
    }

    private async Task YukleAsync()
    {
        var sahalar = await _sahaService.ListeleAsync();
        if (sahalar.Count == 0)
        {
            Baslik("Hoş geldiniz", $"{Oturum.IsletmeAdi} açıldı, kuruluma başlayabilirsiniz");
            IlkSahayiEklet();
            return;
        }
        Ustte(UiChrome.Dugme("Yeni rezervasyon", DugmeTuru.Ana, () => Git("rezervasyon"), Simge.Arti));

        var bugun = DateTime.Today;
        var maclar = (await _rezervasyonService.ListeleAsync(bugun)).Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        var siradaki = maclar.Where(x => x.BaslangicDateTime > DateTime.Now).MinBy(x => x.BaslangicDateTime);
        Baslik(maclar.Count == 0 ? "Bugün maç yok" : $"Bugün {maclar.Count} maç var",
            bugun.ToString("d MMMM dddd", Metin.Tr) + (siradaki is null ? "" : $", sıradaki maç saat {Metin.Saat(siradaki.BaslangicSaati)}"));

        _serit.Goster(sahalar, maclar);
        var seritBoyu = _seritKart.CerceveBoyu + _serit.IcerikBoyu;
        UiChrome.SatirBoyu(_duzen, 1, seritBoyu);
        _bos.Goster($"{_serit.BosSaat}", sahalar.Count == 1 ? sahalar[0].Ad : $"{sahalar.Count} sahada toplam");

        var gelecek = (await _rezervasyonService.AralikListeleAsync(bugun, bugun.AddDays(7)))
            .Where(x => x.Durum != RezervasyonDurumu.Iptal && x.BitisDateTime > DateTime.Now).ToList();
        _siradaki.Goster(gelecek);
        _hafta7.Goster($"{gelecek.Count} maç", gelecek.Count == 0 ? "Henüz rezervasyon yok" : $"İlki {Metin.Gun(gelecek[0].Tarih).ToLower(Metin.Tr)} {Metin.Saat(gelecek[0].BaslangicSaati)}");

        // Bugünün borçları üstte, ardından ödemesi unutulmuş eski maçlar.
        List<Rezervasyon> borclular = (await _rezervasyonService.AralikListeleAsync(bugun.AddMonths(-2), bugun))
            .Where(x => x.Durum != RezervasyonDurumu.Iptal && x.KalanTutar > 0)
            .OrderByDescending(x => x.Tarih).ThenBy(x => x.BaslangicSaati).ToList();
        _borc.Goster(Metin.Para(borclular.Sum(x => x.KalanTutar)), borclular.Count == 0 ? "Bütün ödemeler alındı" : $"{borclular.Count} maçın ödemesi eksik");
        _borclular.Goster(borclular);

        var odemeler = await _kasaService.ListeleAsync(bugun.AddDays(-6), bugun);
        decimal Gelen(DateTime gun) => odemeler.Where(o => o.Tutar > 0 && o.OdemeTarihi.Date == gun).Sum(o => o.Tutar);
        _kasa.Goster(Metin.Para(Gelen(bugun)), $"Son 7 günde {Metin.Para(odemeler.Where(o => o.Tutar > 0).Sum(o => o.Tutar))}");
        _hafta.Goster(Enumerable.Range(-6, 7).Select(i => bugun.AddDays(i)).Select(g => (g == bugun ? "Bugün" : g.ToString("ddd", Metin.Tr), Gelen(g))));

        var azalan = await _urunService.KritikStokListeleAsync();
        EnAzBoy(146 + 14 + 14 + 300 + (azalan.Count > 0 ? 112 : 0), seritBoyu); // Saha sayısı arttıkça sayfa uzar, listeler ezilmez
        if (azalan.Count == 0) return;
        _stok.Goster([new("Stoku azalan ürünler", string.Join(", ", azalan.Take(6).Select(x => $"{x.Ad} ({x.StokAdedi})")), Simge.Kutu, RozetTuru.Sari, () => Git("urun"))]);
        UiChrome.SatirGoster(_duzen, 3, 98.Px());
    }
}
