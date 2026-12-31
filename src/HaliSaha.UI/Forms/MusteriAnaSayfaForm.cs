using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşteri ana sayfası: sıradaki maç ve sahaların bugünkü boş saatleri.</summary>
public class MusteriAnaSayfaForm : SayfaForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly IAnalizService _analizService;
    private readonly IIsletmeService _isletmeService;

    private readonly Etiket _macBaslik = UiChrome.Yazi("", 28f, Color.White, 58, kalin: true);
    private readonly Etiket _macBilgi = UiChrome.Yazi("", 11.5f, Tema.PrimarySoluk, 58);
    private readonly SimpleButton _btnMaclar, _btnSiparis;
    private readonly HaliSahaKutusu _haliSaha = new();
    private readonly Panel _sahalar = new();
    private readonly GridControl _grid;

    public MusteriAnaSayfaForm(IRezervasyonService rezervasyonService, ISahaService sahaService, IAnalizService analizService, IIsletmeService isletmeService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        _analizService = analizService;
        _isletmeService = isletmeService;

        (_grid, var view) = DxGrid.Olustur("Yaklaşan maçınız yok.", Simge.Takvim);
        view.RowClick += (_, _) => Git("rezervasyonlarim");
        _btnMaclar = UiChrome.Dugme("Rezervasyonlarım", DugmeTuru.YesilUstu, () => Git("rezervasyonlarim"), Simge.Liste);
        _btnSiparis = UiChrome.Dugme("Bu Maça Ürün Sipariş Et", DugmeTuru.YesilUstu, () => Git("siparis"), Simge.Sepet);
        var btnRezerve = UiChrome.Dugme("Rezervasyon Yap", DugmeTuru.Beyaz, () => Git("rezerve"), Simge.Arti);
        var dugmeler = UiChrome.AracSatiri([btnRezerve, _btnSiparis, _btnMaclar]);
        dugmeler.Dock = DockStyle.Top;
        var yazilar = new Panel { Dock = DockStyle.Fill };
        foreach (var parca in new Control[] { UiChrome.Yazi($"Merhaba {Oturum.AktifMusteri?.AdSoyad.Split(' ')[0]}, sıradaki maçınız", 11.5f, Tema.PrimarySoluk, 28), _macBaslik, _macBilgi, UiChrome.Bosluk(12), dugmeler })
        {
            yazilar.Controls.Add(parca);
            parca.BringToFront();
        }
        var mac = new Kart { BackColor = Tema.Primary };
        mac.Paint += (_, e) => SahaCizgileri.Ciz(e.Graphics, mac.Size);
        yazilar.Dock = DockStyle.Left;
        yazilar.Width = 640.Px();
        mac.Controls.Add(yazilar);
        _btnSiparis.Visible = false;

        Controls.Add(UiChrome.Alt(14,
            (268, mac),
            (50, UiChrome.Yan(0, (0, BolumAdi("Bugün Boş Saatler")), (380, UiChrome.Kutu(_haliSaha, 380)), (6, new Panel()))),
            (256, _sahalar), (0, DxGrid.Sigan(new Kart("Yaklaşan Maçlarınız"), _grid))));
        EnAzBoy(926);
        _haliSaha.Secildi += async () => await Calistir(SahalariGosterAsync);
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private static Etiket BolumAdi(string ad)
    {
        var e = UiChrome.Yazi(ad, 15f, Tema.OnSurface, kalin: true);
        e.Padding = new Padding(6.Px(), 0, 0, 0);
        return e;
    }

    private async Task YukleAsync()
    {
        var tumu = await _rezervasyonService.MusteriyeGoreListeleAsync(Oturum.AktifMusteri!.Id);
        Oturum.MusteriIsletmeId ??= tumu.FirstOrDefault()?.Saha.IsletmeId; // En son oynadığı halı saha seçili gelir
        var maclar = tumu
            .Where(x => x.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.Beklemede && x.BitisDateTime >= DateTime.Now)
            .OrderBy(x => x.BaslangicDateTime).ToList();
        var siradaki = maclar.FirstOrDefault();
        DxGrid.Bind(_grid, maclar.Select(x => new
        {
            Tarih = Metin.Gun(x.Tarih), Saat = Metin.SaatAraligi(x.BaslangicSaati, x.BitisSaati), 
            HaliSaha = x.Saha.Isletme.Ad, SahaAdi = x.Saha.Ad,
            Kalan = x.KalanTutar, Durum = Metin.Durum(x)
        }).ToList(), secimsiz: true, "Kalan");
        _macBaslik.Text = siradaki is null ? "Planlanmış maçınız yok"
            : $"{Metin.Gun(siradaki.Tarih)}, {Metin.SaatAraligi(siradaki.BaslangicSaati, siradaki.BitisSaati)}";
        _macBilgi.Text = siradaki is null ? "Aşağıdan boş bir saat seçerek hemen rezervasyon yapabilirsiniz."
            : $"{siradaki.Saha.Isletme.Ad}, {siradaki.Saha.Ad}\n{(siradaki.KalanTutar > 0 ? $"Tesiste ödenecek: {Metin.Para(siradaki.KalanTutar)}" : "Ödemeniz tamamlandı")}";
        _btnSiparis.Visible = siradaki is not null;

        _haliSaha.Doldur(await _isletmeService.ListeleAsync());
        await SahalariGosterAsync();
    }

    private async Task SahalariGosterAsync()
    {
        var doluluk = (await _analizService.TumSahalarGunlukAsync(DateTime.Today)).ToDictionary(x => x.SahaId);
        var kartlar = (await _sahaService.ListeleAsync(isletmeId: _haliSaha.Secili?.Id ?? 0)).Select(s => (Saha: s, Kart: new Kart(s.Ad, new Rozet($"{Metin.Para(s.SaatlikUcret)} / saat", RozetTuru.Yesil)))).ToList();
        foreach (var eski in _sahalar.Controls.Cast<Control>().ToList()) eski.Dispose();
        if (kartlar.Count == 0) _sahalar.Controls.Add(new BosDurum(Simge.Saha, "Bu halı sahada henüz saha yok."));
        else _sahalar.Controls.Add(UiChrome.Yan(14, kartlar.Select(x => (0, (Control)x.Kart)).ToArray()));
        // Saatler kart yerine oturduktan sonra eklenir; önce eklenirse gereksiz kaydırma çubuğu çıkar.
        foreach (var (saha, kart) in kartlar)
            SaatleriEkle(kart, saha, doluluk[saha.Id].Slotlar.Where(x => x.Musait).Select(x => x.Baslangic).ToList());
    }

    private void SaatleriEkle(Kart kart, Saha saha, List<TimeSpan> bos)
    {
        kart.Controls.Add(UiChrome.Yazi(saha.Aciklama ?? "", 10f, Tema.OnCardMuted, 40));
        if (bos.Count == 0)
        {
            var yok = new BosDurum(Simge.Saat, "Bugün boş saat kalmadı.");
            kart.Controls.Add(yok);
            yok.BringToFront();
            return;
        }
        var saatler = new KartDizisi(68, 96, 46, 8);
        kart.Controls.Add(saatler);
        saatler.BringToFront();
        saatler.Goster(bos.Select(saat => UiChrome.Dugme(Metin.Saat(saat), DugmeTuru.Sade, () => Git("rezerve", (saha.Id, saat)))));
    }
}
