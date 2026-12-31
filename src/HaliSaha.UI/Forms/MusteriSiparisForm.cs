using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Müşterinin yaklaşan maçı için ürün siparişi vermesi; ödeme tesiste alınır.</summary>
public class MusteriSiparisForm : SayfaForm
{
    private readonly IUrunService _urunService;
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISatisService _satisService;

    private readonly UrunVitrini _vitrin = new();
    private readonly SepetPaneli _sepet = new("Sepetiniz boş.\nEklemek istediğiniz ürüne tıklayın.");
    private readonly LookUpEdit _cmbMac = new();
    private readonly SiganAlan _sepetAlani;
    private readonly SimpleButton _btnSiparis;
    private List<Rezervasyon> _maclar = [];
    private int? _isletmeId;
    private bool _yukleniyor;

    public MusteriSiparisForm(IUrunService urunService, IRezervasyonService rezervasyonService, ISatisService satisService)
    {
        _urunService = urunService;
        _rezervasyonService = rezervasyonService;
        _satisService = satisService;
        _btnSiparis = UiChrome.Dugme("Siparişi Ver", DugmeTuru.Ana, async () => await Calistir(SiparisVerAsync, _btnSiparis), Simge.Onay);
        _btnSiparis.Dock = DockStyle.Fill;

        var alt = UiChrome.Alt(0, (96, UiChrome.Alan("Hangi maç için?", _cmbMac)), (52, _btnSiparis));
        alt.Dock = DockStyle.Bottom;
        alt.Height = 148.Px();
        var kart = new Kart("Sepetim", UiChrome.Dugme("Boşalt", DugmeTuru.Sade, _sepet.Temizle, Simge.Sil));
        kart.Controls.Add(_sepet);
        kart.Controls.Add(alt);
        _sepet.BringToFront();
        _sepetAlani = new SiganAlan(kart, () => _sepet.IcerikBoyu + alt.Height + 12.Px());
        Controls.Add(UiChrome.Yan(14, (0, _vitrin), (430, _sepetAlani)));

        _vitrin.Secildi += _sepet.Ekle;
        _sepet.Degisti += SepetDegisti;
        SepetDegisti();
        _cmbMac.EditValueChanged += async (_, _) => { if (!_yukleniyor) await Calistir(UrunleriYukleAsync); };
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private void SepetDegisti()
    {
        _sepetAlani.Yenile();
        _btnSiparis.Text = _sepet.Bos ? "Siparişi Ver" : $"Siparişi Ver – {Metin.Para(_sepet.Toplam)}";
        _btnSiparis.Enabled = !_sepet.Bos && _maclar.Count > 0;
    }

    private async Task YukleAsync()
    {
        _maclar = (await _rezervasyonService.MusteriyeGoreListeleAsync(Oturum.AktifMusteri!.Id))
            .Where(x => x.Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.Beklemede && x.BitisDateTime >= DateTime.Now)
            .OrderBy(x => x.BaslangicDateTime).ToList();
        _cmbMac.Properties.DataSource = _maclar
            .Select(x => new { x.Id, Mac = $"{Metin.Gun(x.Tarih)} {Metin.Saat(x.BaslangicSaati)}, {x.Saha.Isletme.Ad}", Saha = x.Saha.Ad }).ToList();
        _cmbMac.Properties.ValueMember = "Id";
        _cmbMac.Properties.DisplayMember = "Mac";
        _cmbMac.Properties.Columns.Clear();
        _cmbMac.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Mac", 300.Px(), "Maç"));
        _cmbMac.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Saha", 120.Px(), "Saha"));
        _cmbMac.Properties.PopupWidth = 440.Px();
        _cmbMac.Properties.ShowHeader = _cmbMac.Properties.ShowFooter = false;
        _cmbMac.Properties.NullText = "Önce rezervasyon yapmalısınız";
        var secili = _cmbMac.EditValue as int? ?? Parametre as int?;
        _yukleniyor = true;
        _cmbMac.EditValue = (_maclar.FirstOrDefault(x => x.Id == secili) ?? _maclar.FirstOrDefault())?.Id;
        _yukleniyor = false;
        await UrunleriYukleAsync();
    }

    /// <summary>Ürünler maçın oynanacağı halı sahanındır; başka halı sahaya geçilince sepet boşalır.</summary>
    private async Task UrunleriYukleAsync()
    {
        var isletmeId = _maclar.FirstOrDefault(x => x.Id.Equals(_cmbMac.EditValue))?.Saha.IsletmeId ?? Oturum.MusteriIsletmeId;
        if (_isletmeId != isletmeId) _sepet.Temizle();
        _isletmeId = isletmeId;
        _vitrin.Goster(isletmeId is null ? [] : await _urunService.ListeleAsync(isletmeId: isletmeId));
        SepetDegisti();
    }

    private async Task SiparisVerAsync()
    {
        if (_cmbMac.EditValue is not int macId) throw new BusinessException("Siparişin hangi maç için olduğunu seçin.");
        await _satisService.SatisYapAsync(Oturum.AktifMusteri!.Id, macId, null, _sepet.Kalemler, odemeTipi: null);
        _sepet.Temizle();
        await YukleAsync();
        Bildir("Siparişiniz alındı. Ödemeyi tesiste yapabilirsiniz.");
    }
}
