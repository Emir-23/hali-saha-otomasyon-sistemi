using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Pricing;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>
/// Rezervasyonlar: solda günün saha takvimi, sağda yeni kayıt formu veya seçilen rezervasyonun ayrıntısı.
/// </summary>
public class RezervasyonForm : SayfaForm
{
    private const decimal KaporaTutari = 500;

    private enum OdemePlani { MacGunu, Kapora, Tamami }

    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly IMusteriService _musteriService;
    private readonly IKasaService _kasaService;
    private readonly IIsletmeService _isletmeService;

    private readonly SahaTakvimi _takvim = new() { Dock = DockStyle.Fill };
    private readonly DateEdit _dtTarih = new();

    private readonly LookUpEdit _cmbSaha = new();
    private readonly SaatKutusu _cmbBas = new();
    private readonly SaatKutusu _cmbBit = new();
    private readonly SecimCubugu<bool> _musteriTuru = new([("Kayıtlı müşteri", false), ("Telefonla arayan", true)], esit: true);
    private readonly SearchLookUpEdit _cmbMusteri = new();
    private readonly TextEdit _txtTel = new();
    private readonly TextEdit _txtAd = new();
    private readonly SecimCubugu<OdemePlani> _odemePlani = new(
        [("Maç günü", OdemePlani.MacGunu), ("500 ₺ kapora", OdemePlani.Kapora), ("Tamamı", OdemePlani.Tamami)], esit: true);
    private readonly SecimCubugu<OdemeTipi> _odemeTipi = new(
        [("Nakit", OdemeTipi.Nakit), ("Kart", OdemeTipi.Kart), ("Havale", OdemeTipi.Havale)], esit: true);
    private readonly Etiket _lblTutar = UiChrome.Yazi("", 18f, Tema.YesilYazi, 50, kalin: true);
    private readonly Etiket _lblZam = UiChrome.Yazi("", 10f, Tema.OnCardMuted, 26);
    private readonly SimpleButton _btnEkle;
    private readonly Panel _kayitliAlan, _yeniAlan, _odemeTipiAlan;
    private readonly Kart _yeniKart;

    private readonly Kart _detayKart;
    private readonly Etiket _detayAd = UiChrome.Yazi("", 15f, boy: 32, kalin: true);
    private readonly Etiket _detayBilgi = UiChrome.Yazi("", 10.5f, Tema.OnCardMuted, 80);
    private readonly Etiket _detayPara = UiChrome.Yazi("", 10.5f, boy: 80);
    private readonly Rozet _detayDurum = new();
    private readonly SimpleButton _btnOdeme, _btnIptal;

    private readonly Kart _listeKart = new Kart("Günün Rezervasyonları");
    private readonly GridControl _grid;
    private readonly GridView _view;

    private IFiyatlandirmaStratejisi _fiyat = new StandartFiyatlandirma();
    private List<Saha> _sahalar = [];
    private List<Rezervasyon> _gunun = [];
    private Rezervasyon? _secili;
    private bool _takvimdenSeciliyor;

    public RezervasyonForm(IRezervasyonService rezervasyonService, ISahaService sahaService, IMusteriService musteriService,
        IKasaService kasaService, IIsletmeService isletmeService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        _musteriService = musteriService;
        _kasaService = kasaService;
        _isletmeService = isletmeService;

        (_grid, _view) = DxGrid.Olustur("Bu gün için rezervasyon yok.", Simge.Takvim);
        _btnEkle = UiChrome.Dugme("Rezervasyonu Kaydet", DugmeTuru.Ana, async () => await Calistir(EkleAsync, _btnEkle), Simge.Onay);
        _btnOdeme = UiChrome.Dugme("Ödeme Al", DugmeTuru.Ana, () => Git("kasa", _secili?.Id), Simge.Kasa);
        _btnIptal = UiChrome.Dugme("Rezervasyonu İptal Et", DugmeTuru.Tehlike, async () => await IptalAsync(), Simge.Kapat);
        _dtTarih.DateTime = DateTime.Today;
        _dtTarih.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        _dtTarih.Properties.DisplayFormat.FormatString = "d MMMM dddd";
        _dtTarih.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _txtTel.Properties.NullValuePrompt = "05XX XXX XX XX";

        _kayitliAlan = UiChrome.Alan("Müşteri (ad veya telefonla arayın)", _cmbMusteri);
        _yeniAlan = UiChrome.Yan(12, (0, UiChrome.Alan("Telefon", _txtTel)), (0, UiChrome.Alan("Ad soyad", _txtAd)));
        _odemeTipiAlan = UiChrome.Alan("Nasıl ödendi?", _odemeTipi);
        _yeniAlan.Visible = _odemeTipiAlan.Visible = false;

        _yeniKart = new Kart("Yeni Rezervasyon").Diz(
            UiChrome.Yan(8, (-40, UiChrome.Alan("Saha", _cmbSaha)), (-31, UiChrome.Alan("Başlangıç", _cmbBas)), (-29, UiChrome.Alan("Bitiş", _cmbBit))),
            _musteriTuru, UiChrome.Bosluk(8), _kayitliAlan, _yeniAlan,
            UiChrome.Alan("Ödeme ne zaman?", _odemePlani), _odemeTipiAlan,
            _lblZam,
            UiChrome.Yan(12, (0, _lblTutar), (226, _btnEkle)));

        _detayKart = new Kart("Rezervasyon",
                _detayDurum, UiChrome.Dugme("", DugmeTuru.Sade, YeniKayda, Simge.Kapat))
            .Diz(_detayAd, _detayBilgi, _detayPara, UiChrome.Bosluk(8), Boy(_btnOdeme), UiChrome.Bosluk(8), Boy(_btnIptal));
        _detayKart.Visible = false;
        Controls.Add(UiChrome.Yan(14, (0, TakvimKarti()), (480, SagKolon())));

        _takvim.AralikSecildi += AralikSec;
        _takvim.RezervasyonSecildi += AyrintiGoster;
        _view.RowClick += (_, _) => { if (_gunun.FirstOrDefault(x => x.Id == DxGrid.SeciliId(_view)) is { } r) AyrintiGoster(r); };
        _dtTarih.EditValueChanged += async (_, _) => { YeniKayda(); await Calistir(GunuYukleAsync); };
        _cmbSaha.EditValueChanged += (_, _) => SahaDegisti();
        _cmbBas.EditValueChanged += (_, _) =>
        {
            if (_cmbBas.Saat is { } bas && (_cmbBit.Saat is not { } bit || bit <= bas)) _cmbBit.Saat = bas + TimeSpan.FromHours(1);
            TutarGoster();
        };
        _cmbBit.EditValueChanged += (_, _) => TutarGoster();
        _musteriTuru.Secildi += yeni => { _kayitliAlan.Visible = !yeni; _yeniAlan.Visible = yeni; };
        _odemePlani.Secildi += plan => _odemeTipiAlan.Visible = plan != OdemePlani.MacGunu;
        Load += async (_, _) => await Calistir(async () =>
        {
            await ListeleriDoldurAsync();
            if (_sahalar.Count == 0)
            {
                IlkSahayiEklet();
                return;
            }
            await GunuYukleAsync();
            ParametreyiUygula();
        });
    }

    /// <summary>Ana sayfadaki gün şeridinden gelen seçim: boş saat forma yazılır, dolu saatin ayrıntısı açılır.</summary>
    private void ParametreyiUygula()
    {
        if (Parametre is (int sahaId, TimeSpan saat))
        {
            _cmbSaha.EditValue = sahaId;
            _cmbBas.Saat = saat;
        }
        else if (Parametre is int id && _gunun.FirstOrDefault(x => x.Id == id) is { } r) AyrintiGoster(r);
    }

    private static SimpleButton Boy(SimpleButton b)
    {
        b.Height = 50.Px();
        return b;
    }

    private Kart TakvimKarti()
    {
        var kart = new Kart();
        var renkler = new Control[] { new Rozet("Ödendi", RozetTuru.Yesil), new Rozet("Ödeme bekliyor", RozetTuru.Sari), new Rozet("Tamamlandı") };
        var tarih = UiChrome.Kutu(_dtTarih, 210);
        var ust = UiChrome.AracSatiri(
            [
                UiChrome.Dugme("", DugmeTuru.Sade, () => GunDegistir(-1), Simge.Sol), tarih,
                UiChrome.Dugme("", DugmeTuru.Sade, () => GunDegistir(1), Simge.Sag),
                UiChrome.Dugme("Bugün", DugmeTuru.Sade, () => _dtTarih.DateTime = DateTime.Today)
            ],
            renkler);
        ust.Dock = DockStyle.Top;
        // Dar pencerede önce renk açıklaması gizlenir, gün seçimi hep görünür kalır.
        ust.SizeChanged += (_, _) =>
        {
            var sigar = ust.Width > 790.Px();
            foreach (var r in renkler) r.Visible = sigar;
            tarih.Width = Math.Clamp(ust.Width - 230.Px(), 150.Px(), 210.Px());
        };
        kart.Controls.Add(_takvim);
        kart.Controls.Add(UiChrome.Bosluk(12));
        kart.Controls.Add(ust);
        return kart;
    }

    private void GunDegistir(int gun) => _dtTarih.DateTime = _dtTarih.DateTime.AddDays(gun);

    private Panel SagKolon()
    {
        var kolon = new Panel();
        var liste = _listeKart; // Kalan yeri doldurur, takvimle aynı yerde biter
        liste.Controls.Add(_grid);
        // Alçak pencerede birkaç piksele sıkışan liste gizlenir; aynı kayıtlar takvimde görünür.
        kolon.Layout += (_, _) =>
        {
            var kart = _detayKart.Visible ? _detayKart : _yeniKart;
            liste.Visible = kolon.Height - 16.Px() - kart.DogalBoy >= 170.Px();
            kart.Esnet(liste.Visible ? 0 : kolon.Height); // Liste yoksa kart takvimle aynı yerde biter
        };
        kolon.Controls.Add(liste);
        kolon.Controls.Add(UiChrome.Bosluk(16));
        kolon.Controls.Add(_detayKart);
        kolon.Controls.Add(_yeniKart);
        return kolon;
    }

    private async Task ListeleriDoldurAsync()
    {
        _sahalar = await _sahaService.ListeleAsync();
        _cmbSaha.Properties.DataSource = _sahalar;
        _cmbSaha.Properties.ValueMember = nameof(Saha.Id);
        _cmbSaha.Properties.DisplayMember = nameof(Saha.Ad);
        _cmbSaha.Properties.Columns.Add(new LookUpColumnInfo(nameof(Saha.Ad), "Saha"));
        _cmbSaha.Properties.ShowHeader = false;
        _cmbSaha.Properties.ShowFooter = false;
        _cmbSaha.Properties.NullText = "Seçin";
        if (await _isletmeService.GetirAsync(Oturum.AktifKullanici!.IsletmeId!.Value) is { } isletme)
            _fiyat = Fiyatlandirma.Icin(isletme);
        _cmbSaha.EditValue = _sahalar.FirstOrDefault()?.Id;
        await MusterileriDoldurAsync();
    }

    private async Task MusterileriDoldurAsync()
    {
        _cmbMusteri.Properties.DataSource = (await _musteriService.ListeleAsync())
            .Select(m => new { m.Id, m.AdSoyad, m.Telefon, Takim = m.TakimAdi ?? "" }).ToList();
        _cmbMusteri.Properties.ValueMember = "Id";
        _cmbMusteri.Properties.DisplayMember = "AdSoyad";
        _cmbMusteri.Properties.NullText = "Müşteri seçin";
        var gorunum = _cmbMusteri.Properties.View;
        gorunum.Columns.Clear();
        gorunum.Columns.AddVisible("AdSoyad", "Ad Soyad");
        gorunum.Columns.AddVisible("Telefon", "Telefon");
        gorunum.Columns.AddVisible("Takim", "Takım");
    }

    private async Task GunuYukleAsync()
    {
        var gun = _dtTarih.DateTime.Date;
        _gunun = await _rezervasyonService.ListeleAsync(gun);
        _takvim.Goster(gun, _sahalar, _gunun);
        _listeKart.Baslik($"{Metin.Gun(gun)} – {_gunun.Count(x => x.Durum != RezervasyonDurumu.Iptal)} rezervasyon");
        DxGrid.Bind(_grid, _gunun.Select(r => new
        {
            r.Id,
            Saat = Metin.SaatAraligi(r.BaslangicSaati, r.BitisSaati),
            Musteri = r.Musteri.AdSoyad,
            Durum = Metin.Durum(r)
        }).ToList(), secimsiz: true);
        TutarGoster();
    }

    private void AralikSec(Saha saha, TimeSpan bas, TimeSpan bit)
    {
        YeniKayda();
        _takvimdenSeciliyor = true;
        _cmbSaha.EditValue = saha.Id;
        _cmbBas.Saat = bas;
        _cmbBit.Saat = bit;
        TutarGoster();
        _takvimdenSeciliyor = false; // Seçim takvimden geldi; geri gönderilirse takvim kendini sonsuza kadar yeniler
    }

    private void SahaDegisti()
    {
        if (SeciliSaha is { } s)
        {
            _cmbBas.Doldur(s.AcilisSaati, s.KapanisSaati - TimeSpan.FromHours(1));
            _cmbBit.Doldur(s.AcilisSaati + TimeSpan.FromHours(1), s.KapanisSaati);
        }
        TutarGoster();
    }

    private Saha? SeciliSaha => _sahalar.FirstOrDefault(x => x.Id.Equals(_cmbSaha.EditValue));

    private void TutarGoster()
    {
        if (SeciliSaha is not { } saha || _cmbBas.Saat is not { } bas || _cmbBit.Saat is not { } bit || bit <= bas)
        {
            (_lblTutar.Text, _lblZam.Text) = ("—", "");
            return;
        }

        var gun = _dtTarih.DateTime.Date;
        _lblTutar.Text = Metin.Para(_fiyat.Hesapla(saha, gun, bas, bit));
        _lblZam.Text = Metin.Zam(_fiyat.ZamAciklamasi(gun, bas, bit));
        if (!_takvimdenSeciliyor && _secili is null) _takvim.Sec(saha.Id, _dtTarih.DateTime, bas, bit);
    }

    private async Task EkleAsync()
    {
        if (SeciliSaha is not { } saha || _cmbBas.Saat is not { } bas || _cmbBit.Saat is not { } bit)
            throw new BusinessException("Takvimden boş bir saat seçin.");

        var (musteriId, kayitliAd) = await MusteriAsync();
        var rez = await _rezervasyonService.OlusturAsync(new Rezervasyon
        {
            SahaId = saha.Id,
            MusteriId = musteriId,
            Tarih = _dtTarih.DateTime.Date,
            BaslangicSaati = bas,
            BitisSaati = bit,
            OlusturanKullaniciId = Oturum.AktifKullanici?.Id
        });

        if (_odemePlani.Secili != OdemePlani.MacGunu)
        {
            var kapora = _odemePlani.Secili == OdemePlani.Kapora;
            await _kasaService.RezervasyonOdemesiAlAsync(rez.Id, kapora ? Math.Min(KaporaTutari, rez.Tutar) : rez.Tutar,
                _odemeTipi.Secili, Oturum.AktifKullanici?.Id, kapora ? "Kapora" : "Tam ödeme");
        }

        _cmbMusteri.EditValue = null;
        _txtTel.Text = _txtAd.Text = "";
        _cmbBas.Saat = _cmbBit.Saat = null;
        _musteriTuru.Sec(false);
        _odemePlani.Sec(OdemePlani.MacGunu);
        await MusterileriDoldurAsync();
        await GunuYukleAsync();
        Bildir(kayitliAd is null
            ? $"Rezervasyon kaydedildi: {saha.Ad}, {Metin.SaatAraligi(bas, bit)}"
            : $"Rezervasyon kaydedildi. Bu numara {kayitliAd} adına kayıtlı.");
    }

    /// <summary>Rezervasyonun sahibi. Arayan kişinin numarası başka bir adla kayıtlıysa o ad da döner.</summary>
    private async Task<(int Id, string? KayitliAd)> MusteriAsync()
    {
        if (!_musteriTuru.Secili)
            return (_cmbMusteri.EditValue as int? ?? throw new BusinessException("Müşteri seçin. Telefonla arayan biri için \"Telefonla arayan\" bölümünü kullanın."), null);
        if (string.IsNullOrWhiteSpace(_txtAd.Text) || string.IsNullOrWhiteSpace(_txtTel.Text))
            throw new BusinessException("Arayan kişinin telefonunu ve adını yazın.");
        var ad = _txtAd.Text.Trim();
        var m = await _musteriService.ArayanMusteriAsync(ad, _txtTel.Text);
        return (m.Id, string.Equals(m.AdSoyad, ad, StringComparison.CurrentCultureIgnoreCase) ? null : m.AdSoyad);
    }

    private void YeniKayda()
    {
        _secili = null;
        _detayKart.Visible = false;
        _yeniKart.Visible = true;
    }

    private void AyrintiGoster(Rezervasyon r)
    {
        _secili = r;
        var durum = Metin.Durum(r);
        _detayAd.Text = r.Musteri.AdSoyad;
        _detayBilgi.Text = $"{r.Musteri.Telefon}\n{r.Saha.Ad}\n{Metin.Gun(r.Tarih)}, {Metin.SaatAraligi(r.BaslangicSaati, r.BitisSaati)}";
        _detayPara.Text = $"Saha ücreti: {Metin.Para(r.Tutar)}" +
                          (r.EkstraKalan > 0 ? $"\nÖdenmemiş ürün siparişi: {Metin.Para(r.EkstraKalan)}" : "") +
                          (r.Durum == RezervasyonDurumu.Iptal ? "" : $"\nKalan borç: {Metin.Para(r.KalanTutar)}");
        _detayDurum.Goster(durum, Metin.DurumRengi(durum));
        var iptal = r.Durum == RezervasyonDurumu.Iptal;
        _btnOdeme.Visible = !iptal && r.KalanTutar > 0;
        // Saati geçmiş ama ödenmemiş maçta müşteri gelmemiş olabilir; ödenmiş maç iptal edilmez.
        _btnIptal.Visible = !iptal && (!r.Oynandi || r.KalanTutar > 0);
        _btnIptal.Text = r.Oynandi ? "Müşteri Gelmedi, İptal Et" : "Rezervasyonu İptal Et";
        _yeniKart.Visible = false;
        _detayKart.Visible = true;
    }

    private async Task IptalAsync()
    {
        if (_secili is not { } r) return;
        if (!UiHelpers.Onayla(
                $"{r.Musteri.AdSoyad} adına {Metin.SaatAraligi(r.BaslangicSaati, r.BitisSaati)} rezervasyonu iptal edilsin mi?", "Rezervasyon İptali"))
            return;

        await Calistir(async () =>
        {
            await _rezervasyonService.IptalEtAsync(r.Id);
            YeniKayda();
            await GunuYukleAsync();
            Bildir("Rezervasyon iptal edildi.");
        });
    }
}
