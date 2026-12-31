using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Pricing;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşterinin halı saha, saha, gün ve saat seçerek rezervasyon yapması.</summary>
public class MusteriRezerveForm : SayfaForm
{
    private readonly ISahaService _sahaService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IUrunService _urunService;
    private readonly ISatisService _satisService;
    private readonly IAnalizService _analizService;
    private readonly IIsletmeService _isletmeService;

    private readonly HaliSahaKutusu _haliSaha = new();
    private readonly KartDizisi _sahaKartlari = new(135, 460, 200, 14);
    private readonly SecimCubugu<DateTime> _gun = new(Enumerable.Range(0, IRezervasyonService.MusteriGunSayisi).Select(i => DateTime.Today.AddDays(i))
        .Select(g => (g.ToString("d MMM", Metin.Tr) + "\n" + (g == DateTime.Today ? "Bugün" : g.ToString("ddd", Metin.Tr)), g)), esit: true, ayrik: true) { Height = 68.Px() };
    private readonly KartDizisi _saatler = new(126, 230, 64, 10);
    private readonly Etiket _ozet = UiChrome.Yazi("", 11f, boy: 112);
    private readonly Etiket _zam = UiChrome.Yazi("", 10f, Tema.OnCardMuted, 26);
    private readonly Etiket _toplam = UiChrome.Yazi("", 22f, Tema.YesilYazi, 60, kalin: true);
    private readonly EkUrunListesi _ekUrunler = new();
    private readonly SimpleButton _btnTamamla;
    private readonly SiganAlan _ozetAlani, _secimAlani;

    private int? _sahaId;
    private List<Saha> _sahalar = [];
    private TimeSpan? _saat;

    public MusteriRezerveForm(ISahaService sahaService, IRezervasyonService rezervasyonService, IUrunService urunService,
        ISatisService satisService, IAnalizService analizService, IIsletmeService isletmeService)
    {
        _sahaService = sahaService;
        _rezervasyonService = rezervasyonService;
        _urunService = urunService;
        _satisService = satisService;
        _analizService = analizService;
        _isletmeService = isletmeService;
        _btnTamamla = UiChrome.Dugme("Rezervasyonu Tamamla", DugmeTuru.Ana, async () => await Calistir(TamamlaAsync, _btnTamamla), Simge.Onay);
        _btnTamamla.Dock = DockStyle.Bottom;
        _btnTamamla.Height = 52.Px();
        _ekUrunler.Degisti += OzetGoster;

        var secim = new Kart();
        secim.Controls.Add(UiChrome.Alt(0,
            (60, HaliSahaSatiri()),
            (40, UiChrome.Yazi("2. Saha seçin", 13f, kalin: true)), (218, _sahaKartlari),
            (40, UiChrome.Yazi("3. Gün seçin", 13f, kalin: true)), (88, _gun),
            (40, UiChrome.Yazi("4. Boş saate tıklayın", 13f, kalin: true)), (0, _saatler)));

        var ozet = new Kart("Rezervasyon Özeti");
        _ozet.Dock = DockStyle.Top;
        _toplam.Dock = DockStyle.Bottom;
        ozet.Controls.Add(_ekUrunler);
        ozet.Controls.Add(UiChrome.Yazi("Yanına eklemek ister misiniz?", 10f, Tema.OnCardMuted, 30));
        ozet.Controls.Add(_zam);
        ozet.Controls.Add(_ozet);
        ozet.Controls.Add(_toplam);
        ozet.Controls.Add(_btnTamamla);
        _btnTamamla.SendToBack();

        _ozetAlani = new SiganAlan(ozet, () => _ozet.Height + _zam.Height + 30.Px() + _ekUrunler.IcerikBoyu + 12.Px() + _toplam.Height + _btnTamamla.Height);
        _secimAlani = new SiganAlan(secim, () => (60 + 40 * 3 + 218 + 88).Px() + Math.Max(60.Px(), _saatler.IcerikBoyu) + 2);
        _saatler.BoyDegisti += _secimAlani.Yenile;
        Controls.Add(UiChrome.Yan(14, (0, _secimAlani), (410, _ozetAlani)));
        EnAzBoy(900);
        _haliSaha.Secildi += async () => await Calistir(HaliSahaDegistiAsync);
        _gun.Secildi += async _ => await SecimDegistiAsync();
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private Panel HaliSahaSatiri()
    {
        var p = new Panel { Padding = new Padding(0, 0, 0, 14.Px()) };
        var kutu = UiChrome.Kutu(_haliSaha, 420);
        var baslik = UiChrome.Yazi("1. Halı saha seçin", 13f, kalin: true);
        baslik.Dock = DockStyle.Left;
        baslik.Width = 220.Px();
        kutu.Dock = DockStyle.Left;
        p.Controls.Add(kutu);
        p.Controls.Add(baslik);
        p.SizeChanged += (_, _) => kutu.Width = Math.Min(420.Px(), p.Width - baslik.Width);
        return p;
    }

    private async Task YukleAsync()
    {
        _haliSaha.Doldur(await _isletmeService.ListeleAsync());
        await HaliSahaDegistiAsync();
    }

    /// <summary>Sahalar ve ek ürünler seçilen halı sahadan gelir.</summary>
    private async Task HaliSahaDegistiAsync()
    {
        var isletmeId = _haliSaha.Secili?.Id ?? 0;
        (_sahaId, _saat) = (null, null);
        _sahalar = await _sahaService.ListeleAsync(isletmeId: isletmeId);
        _ekUrunler.Goster((await _urunService.ListeleAsync(isletmeId: isletmeId)).Where(x => x.StokAdedi > 0));
        _ozetAlani.Yenile();
        if (_sahalar.Count == 0)
        {
            _sahaKartlari.Goster([new Etiket { Text = "Bu halı sahada henüz saha yok. Başka bir halı saha seçin.", ForeColor = Tema.OnCardMuted }]);
            _saatler.Goster([]);
            OzetGoster();
            return;
        }

        _sahaKartlari.Goster(_sahalar.Select(s => new SahaKarti(s, ayrintili: false, async () => { SahaSec(s.Id); await SecimDegistiAsync(); })));
        SahaSec(_sahalar[0].Id);
        if (Parametre is (int sahaId, TimeSpan saat) && _sahalar.Any(x => x.Id == sahaId))
        {
            Parametre = null; // Yalnızca ilk açılışta uygulanır
            SahaSec(sahaId);
            _saat = saat;
        }
        await SaatleriGosterAsync();
    }

    private void SahaSec(int id)
    {
        _sahaId = id;
        foreach (var kart in _sahaKartlari.Controls.OfType<SahaKarti>()) kart.Isaretle(kart.SahaId == id);
    }

    private async Task SecimDegistiAsync()
    {
        _saat = null;
        await Calistir(SaatleriGosterAsync);
    }

    private async Task SaatleriGosterAsync()
    {
        if (SeciliSaha is not { } saha) return;
        // Saatler sahanın çalışma saatlerinden gelir; dolu ve geçmiş saatler seçilemez.
        var gunluk = await _analizService.GunlukDolulukAsync(saha.Id, _gun.Secili);
        var kutular = gunluk.Slotlar.Where(x => !x.Gecti).Select(slot =>
        {
            var b = UiChrome.Dugme(Metin.SaatAraligi(slot.Baslangic, slot.Bitis) + (slot.Dolu ? "\nDolu" : "\n" + Metin.Para(Fiyat.Hesapla(saha, _gun.Secili, slot.Baslangic, slot.Bitis))), DugmeTuru.Sade, () => SaatSec(slot.Baslangic));
            b.Enabled = slot.Musait;
            b.Tag = slot.Baslangic;
            return (Control)b;
        }).ToList();
        if (kutular.Count == 0)
            kutular.Add(new Etiket { Text = "Bu gün için saat kalmadı. Başka bir gün seçin.", ForeColor = Tema.OnCardMuted });
        _saatler.Goster(kutular);
        SaatSec(_saat);
    }

    private void SaatSec(TimeSpan? saat)
    {
        _saat = saat;
        foreach (var b in _saatler.Controls.OfType<SimpleButton>().Where(x => x.Enabled))
            if (saat is not null && saat.Equals(b.Tag)) Tema.StyleAccentButton(b);
            else Tema.StyleGhostButton(b);
        OzetGoster();
    }

    private Saha? SeciliSaha => _sahalar.FirstOrDefault(x => x.Id == _sahaId);

    private IFiyatlandirmaStratejisi Fiyat => _haliSaha.Secili is { } isletme ? Fiyatlandirma.Icin(isletme) : new StandartFiyatlandirma();

    private void OzetGoster()
    {
        var ucret = 0m;
        _zam.Text = "";
        if (_saat is { } bas && SeciliSaha is { } saha)
        {
            var bit = bas + TimeSpan.FromHours(1);
            ucret = Fiyat.Hesapla(saha, _gun.Secili, bas, bit);
            _zam.Text = Metin.Zam(Fiyat.ZamAciklamasi(_gun.Secili, bas, bit));
        }
        _ozet.Text = $"{_haliSaha.Secili?.Ad}\n{SeciliSaha?.Ad ?? "Saha seçilmedi"}\n{Metin.Gun(_gun.Secili)}\n{(_saat is { } s ? Metin.SaatAraligi(s, s + TimeSpan.FromHours(1)) : "Saat seçilmedi")}";
        _toplam.Text = "Toplam " + Metin.Para(ucret + _ekUrunler.Secili.Sum(x => x.BirimFiyat));
        _btnTamamla.Enabled = _saat is not null;
    }

    private async Task TamamlaAsync()
    {
        if (SeciliSaha is not { } saha || _saat is not { } saat) throw new BusinessException("Boş bir saat seçin.");
        var musteriId = Oturum.AktifMusteri!.Id;
        var rez = await _rezervasyonService.OlusturAsync(new Rezervasyon
        {
            SahaId = saha.Id,
            MusteriId = musteriId,
            Tarih = _gun.Secili,
            BaslangicSaati = saat,
            BitisSaati = saat + TimeSpan.FromHours(1)
        });

        var urunler = _ekUrunler.Secili.Select(x => (x.Id, 1)).ToList();
        if (urunler.Count > 0)
        {
            try
            {
                await _satisService.SatisYapAsync(musteriId, rez.Id, null, urunler, odemeTipi: null);
            }
            catch (BusinessException ex)
            {
                XtraMessageBox.Show($"Rezervasyonunuz oluşturuldu ancak ürünler eklenemedi: {ex.Message}", "Rezervasyon");
            }
        }

        Bildir("Rezervasyonunuz oluşturuldu. Ödemeyi tesiste yapabilirsiniz.");
        Git("rezervasyonlarim");
    }
}
