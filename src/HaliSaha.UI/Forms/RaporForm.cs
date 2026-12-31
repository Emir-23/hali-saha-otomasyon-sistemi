using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraReports.UI;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Reports;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Raporlar: dönem geliri, günlük ödemeler, saha doluluğu, çok satan ürünler; PDF ve Excel çıktısı.</summary>
public class RaporForm : SayfaForm
{
    private readonly IAnalizService _analizService;
    private readonly IKasaService _kasaService;
    private readonly IRezervasyonService _rezervasyonService;

    private readonly SecimCubugu<Donem> _donem = new(DonemUzantilari.Secenekler(Donem.Bugun, Donem.BuHafta, Donem.BuAy, Donem.GecenAy));
    private readonly BilgiKarti _rezervasyon = new("Rezervasyon geliri", Simge.Takvim), _urun = new("Ürün satışı", Simge.Sepet),
        _alinan = new("Alınan ödeme", Simge.Lira), _borc = new("Kalan borç", Simge.Saat);
    private readonly DolulukListesi _doluluk = new();
    private readonly SutunGrafik _gunluk = new("{V:N0} ₺", "Bu dönemde ödeme alınmadı.");
    private readonly GridControl _grid;
    private readonly SiganAlan _dolulukAlani;
    private IsletmeRaporu? _rapor;

    public RaporForm(IAnalizService analizService, IKasaService kasaService, IRezervasyonService rezervasyonService)
    {
        _analizService = analizService;
        _kasaService = kasaService;
        _rezervasyonService = rezervasyonService;
        (_grid, _) = DxGrid.Olustur("Bu dönemde ürün satışı yok.", Simge.Sepet);

        var gunluk = new Kart("Günlere Göre Alınan Ödeme");
        gunluk.Controls.Add(_gunluk);
        var doluluk = new Kart("Sahaların Doluluk Oranı");
        doluluk.Controls.Add(_doluluk);
        _dolulukAlani = new SiganAlan(doluluk, () => _doluluk.IcerikBoyu);
        var urunler = new Kart("En Çok Satan Ürünler");

        Controls.Add(UiChrome.Alt(14,
            (46, UiChrome.AracSatiri([_donem],
            [
                UiChrome.Dugme("Yazdır", DugmeTuru.Sade, () => _rapor?.ShowRibbonPreviewDialog(), Simge.Yazdir),
                UiChrome.Dugme("Excel'e Aktar", DugmeTuru.Sade, () => Kaydet("Excel|*.xlsx", "xlsx", (r, yol) => r.ExportToXlsx(yol)), Simge.Indir),
                UiChrome.Dugme("PDF Kaydet", DugmeTuru.Ana, () => Kaydet("PDF|*.pdf", "pdf", (r, yol) => r.ExportToPdf(yol)), Simge.Indir)
            ], kartDisi: true)),
            (146, UiChrome.Yan(14, (0, _rezervasyon), (0, _urun), (0, _alinan), (0, _borc))),
            (-55, gunluk),
            (-49, UiChrome.Yan(14, (0, _dolulukAlani), (0, DxGrid.Sigan(urunler, _grid))))));

        _donem.Sec(Donem.BuAy, bildir: false);
        _donem.Secildi += async _ => await Calistir(YukleAsync);
        EnAzBoy(916);
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private async Task YukleAsync()
    {
        var (bas, bit) = _donem.Secili.Aralik();
        var ozet = await _analizService.DonemOzetiAsync(bas, bit);
        var odemeler = (await _kasaService.ListeleAsync(bas, bit)).Where(x => x.Tutar > 0).ToList();
        var tahsilat = odemeler.Sum(x => x.Tutar);
        var borclu = (await _rezervasyonService.AralikListeleAsync(bas, bit))
            .Where(x => x.Durum != RezervasyonDurumu.Iptal && x.KalanTutar > 0).ToList();
        var borc = borclu.Sum(x => x.KalanTutar);

        _rezervasyon.Goster(Metin.Para(ozet.RezervasyonGeliri), $"{ozet.ToplamRezervasyon} rezervasyon, {ozet.IptalSayisi} iptal");
        _urun.Goster(Metin.Para(ozet.UrunSatisGeliri), ozet.ToplamRezervasyon == 0 ? "" : $"Maç başına {ozet.UrunSatisGeliri / ozet.ToplamRezervasyon:N0} ₺");
        _alinan.Goster(Metin.Para(tahsilat), $"{odemeler.Count} ödeme");
        _borc.Goster(Metin.Para(borc), $"{borclu.Count} maçın ödemesi eksik");

        var gunluk = Enumerable.Range(0, (bit - bas).Days + 1).Select(i => bas.AddDays(i))
            .Select(g => (Gun: g, Tutar: odemeler.Where(o => o.OdemeTarihi.Date == g).Sum(o => o.Tutar))).ToList();
        _gunluk.Doldur(gunluk.Select(g => (g.Gun.ToString("d MMM", Metin.Tr), (double)g.Tutar)).ToList());
        _doluluk.Goster(ozet.SahaOzetleri.Select(x => (x.SahaAdi, x.DolulukYuzdesi, $"{x.DoluSlot} saat dolu, {x.BosSlot} saat boş")));
        _dolulukAlani.Yenile();
        DxGrid.Bind(_grid, ozet.CokSatanUrunler.Select(u => new { Urun = u.UrunAdi, u.Adet, u.Ciro }).ToList(), secimsiz: true);

        _rapor?.Dispose();
        _rapor = new IsletmeRaporu(Oturum.IsletmeAdi, ozet, tahsilat, borc, gunluk);
    }

    private void Kaydet(string filtre, string uzanti, Action<IsletmeRaporu, string> aktar)
    {
        if (_rapor is null) return;
        using var dlg = new SaveFileDialog { Filter = filtre, FileName = $"hali-saha-rapor-{DateTime.Today:yyyyMMdd}.{uzanti}" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            aktar(_rapor, dlg.FileName);
            Bildir($"Rapor kaydedildi: {Path.GetFileName(dlg.FileName)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show("Dosya yazılamadı. Dosya başka bir programda açık olabilir.", "Raporlar");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _rapor?.Dispose();
        base.Dispose(disposing);
    }
}
