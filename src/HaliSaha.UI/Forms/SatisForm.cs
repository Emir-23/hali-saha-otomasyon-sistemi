using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Ürün satışı: solda ürünler, sağda sepet ve ödeme.</summary>
public class SatisForm : SayfaForm
{
    private readonly ISatisService _satisService;
    private readonly IUrunService _urunService;
    private readonly IMusteriService _musteriService;

    private readonly UrunVitrini _vitrin = new();
    private readonly SepetPaneli _sepet = new("Sepet boş.\nSatmak istediğiniz ürüne tıklayın.");
    private readonly Kart _kart;
    private readonly SearchLookUpEdit _cmbMusteri = new();
    private readonly SecimCubugu<OdemeTipi> _odeme = new(
        [("Nakit", OdemeTipi.Nakit), ("Kart", OdemeTipi.Kart), ("Havale", OdemeTipi.Havale)], esit: true);
    private readonly SiganAlan _sepetAlani;
    private readonly SimpleButton _btnTamamla;

    public SatisForm(ISatisService satisService, IUrunService urunService, IMusteriService musteriService)
    {
        _satisService = satisService;
        _urunService = urunService;
        _musteriService = musteriService;

        _btnTamamla = UiChrome.Dugme("Satışı Tamamla", DugmeTuru.Ana, async () => await Calistir(SatisYapAsync, _btnTamamla), Simge.Onay);
        _btnTamamla.Dock = DockStyle.Fill;
        var alt = UiChrome.Alt(0,
            (86, UiChrome.Alan("Müşteri (isteğe bağlı)", _cmbMusteri)),
            (96, UiChrome.Alan("Ödeme türü", _odeme)),
            (52, _btnTamamla));
        alt.Dock = DockStyle.Bottom;
        alt.Height = 234.Px();

        _kart = new Kart("Sepet", UiChrome.Dugme("Boşalt", DugmeTuru.Sade, _sepet.Temizle, Simge.Sil));
        _kart.Controls.Add(_sepet);
        _kart.Controls.Add(alt);
        _sepet.BringToFront();
        _sepetAlani = new SiganAlan(_kart, () => _sepet.IcerikBoyu + alt.Height + 12.Px());
        Controls.Add(UiChrome.Yan(14, (0, _vitrin), (430, _sepetAlani)));

        _vitrin.Secildi += _sepet.Ekle;
        _sepet.Degisti += SepetDegisti;
        SepetDegisti();
        Load += async (_, _) => await Calistir(YukleAsync);
    }

    private void SepetDegisti()
    {
        _sepetAlani.Yenile();
        _kart.Baslik(_sepet.Bos ? "Sepet" : $"Sepet ({_sepet.AdetToplami} ürün)");
        _btnTamamla.Text = _sepet.Bos ? "Satışı Tamamla" : $"Satışı Tamamla – {Metin.Para(_sepet.Toplam)}";
        _btnTamamla.Enabled = !_sepet.Bos;
    }

    private async Task YukleAsync()
    {
        _vitrin.Goster(await _urunService.ListeleAsync());
        _cmbMusteri.Properties.DataSource = (await _musteriService.ListeleAsync())
            .Select(m => new { m.Id, m.AdSoyad, m.Telefon }).ToList();
        _cmbMusteri.Properties.ValueMember = "Id";
        _cmbMusteri.Properties.DisplayMember = "AdSoyad";
        _cmbMusteri.Properties.NullText = "Kayıtsız müşteri";
        _cmbMusteri.Properties.View.Columns.Clear();
        _cmbMusteri.Properties.View.Columns.AddVisible("AdSoyad", "Ad Soyad");
        _cmbMusteri.Properties.View.Columns.AddVisible("Telefon", "Telefon");
    }

    private async Task SatisYapAsync()
    {
        var satis = await _satisService.SatisYapAsync(_cmbMusteri.EditValue as int?, null, Oturum.AktifKullanici?.Id,
            _sepet.Kalemler, _odeme.Secili);
        _sepet.Temizle();
        _cmbMusteri.EditValue = null;
        await YukleAsync();
        Bildir($"Satış tamamlandı: {Metin.Para(satis.ToplamTutar)}");
    }
}
