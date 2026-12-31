using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşterinin yaklaşan, geçmiş ve iptal edilen rezervasyonları.</summary>
public class MusteriRezervasyonlarimForm : SayfaForm
{
    private enum Liste { Yaklasan, Gecmis, Iptal }

    private readonly IRezervasyonService _rezervasyonService;
    private readonly SecimCubugu<Liste> _secim = new([("Yaklaşan", Liste.Yaklasan), ("Geçmiş", Liste.Gecmis), ("İptal edilen", Liste.Iptal)]);
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly SimpleButton _btnSiparis, _btnIptal;
    private List<Rezervasyon> _tumu = [];

    public MusteriRezervasyonlarimForm(IRezervasyonService rezervasyonService)
    {
        _rezervasyonService = rezervasyonService;
        (_grid, _view) = DxGrid.Olustur("Bu bölümde rezervasyon yok.", Simge.Takvim);
        _btnSiparis = UiChrome.Dugme("Ürün Sipariş Et", DugmeTuru.Sade, () => Git("siparis", DxGrid.SeciliId(_view)), Simge.Sepet);
        _btnIptal = UiChrome.Dugme("İptal Et", DugmeTuru.Tehlike, async () => await IptalAsync(), Simge.Kapat);

        Controls.Add(UiChrome.Alt(14,
            (46, UiChrome.AracSatiri([_secim], [_btnIptal, _btnSiparis, UiChrome.Dugme("Rezervasyon Yap", DugmeTuru.Ana, () => Git("rezerve"), Simge.Arti)], kartDisi: true)),
            (0, DxGrid.Sigan(new Kart(), _grid))));
        _secim.Secildi += _ => Goster();
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private static Liste Grup(Rezervasyon r) => r.Durum == RezervasyonDurumu.Iptal ? Liste.Iptal
        : r.Oynandi ? Liste.Gecmis : Liste.Yaklasan;

    private async Task YukleAsync()
    {
        _tumu = await _rezervasyonService.MusteriyeGoreListeleAsync(Oturum.AktifMusteri!.Id);
        _secim.YaziDegistir(Liste.Yaklasan, $"Yaklaşan ({_tumu.Count(x => Grup(x) == Liste.Yaklasan)})");
        Goster();
    }

    private void Goster()
    {
        var liste = _tumu.Where(x => Grup(x) == _secim.Secili);
        if (_secim.Secili == Liste.Yaklasan) liste = liste.OrderBy(x => x.BaslangicDateTime); // En yakın maç üstte
        var satirlar = liste.Select(x => new
        {
            x.Id,
            Tarih = x.Tarih.ToString("d MMMM yyyy, dddd", Metin.Tr),
            Saat = Metin.SaatAraligi(x.BaslangicSaati, x.BitisSaati),
            HaliSaha = x.Saha.Isletme.Ad,
            SahaAdi = x.Saha.Ad,
            Ekstra = string.Join(", ", x.Satislar.Where(s => s.Aktif).SelectMany(s => s.Detaylar).Select(d => $"{d.Adet} {d.Urun?.Ad}")),
            Tutar = x.Tutar + x.Satislar.Where(s => s.Aktif).Sum(s => s.ToplamTutar),
            Durum = Metin.Durum(x)
        }).ToList();
        DxGrid.Bind(_grid, satirlar, secimsiz: false, "Ekstra");
        _btnIptal.Visible = _btnSiparis.Visible = _secim.Secili == Liste.Yaklasan && satirlar.Count > 0;
    }

    private async Task IptalAsync()
    {
        if (_tumu.FirstOrDefault(x => x.Id == DxGrid.SeciliId(_view)) is not { } r) return;
        if (!UiHelpers.Onayla($"{Metin.Gun(r.Tarih)}, {Metin.SaatAraligi(r.BaslangicSaati, r.BitisSaati)} rezervasyonunuz iptal edilsin mi?", "Rezervasyon İptali"))
            return;
        await Calistir(async () =>
        {
            await _rezervasyonService.MusteriIptalEtAsync(r.Id, Oturum.AktifMusteri!.Id);
            await YukleAsync();
            Bildir("Rezervasyonunuz iptal edildi.");
        });
    }
}
