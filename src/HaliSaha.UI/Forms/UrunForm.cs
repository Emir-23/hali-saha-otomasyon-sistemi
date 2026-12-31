using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Ürünler ve stok: solda liste, sağda ekleme/düzenleme formu.</summary>
public class UrunForm : SayfaForm
{
    private readonly IUrunService _service;
    private readonly GridControl _grid;
    private readonly GridView _view;
    private readonly SecimCubugu<string> _kategori = new([("Tümü", ""), ("İçecek", "İçecek"), ("Kiralama", "Kiralama"), ("Ekipman", "Ekipman")]);
    private readonly Kart _form = new("Yeni Ürün");
    private readonly TextEdit _txtAd = new();
    private readonly ComboBoxEdit _cmbKategori = new();
    private readonly SpinEdit _numFiyat = new(), _numStok = new(), _numKritik = new();
    private readonly SimpleButton _btnYeni, _btnKaydet, _btnDurum;
    private List<Urun> _urunler = [];
    private Urun? _secili;

    public UrunForm(IUrunService service)
    {
        _service = service;
        (_grid, _view) = DxGrid.Olustur("Bu kategoride ürün yok.", Simge.Kutu);
        _numFiyat.Properties.IsFloatValue = true;
        _numFiyat.Properties.EditMask = "n2";
        foreach (var n in new[] { _numFiyat, _numStok, _numKritik })
        {
            n.Properties.MaxValue = 100_000;
            n.Properties.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        }
        _cmbKategori.Properties.Items.AddRange(new[] { "İçecek", "Kiralama", "Ekipman" });

        _btnYeni = UiChrome.Dugme("Yeni Ürün", DugmeTuru.Sade, FormuTemizle, Simge.Arti);
        _btnKaydet = UiChrome.Dugme("Kaydet", DugmeTuru.Ana, async () => await Calistir(KaydetAsync, _btnKaydet), Simge.Onay);
        _btnKaydet.Height = 50.Px();
        _btnDurum = UiChrome.Dugme("Satıştan Kaldır", DugmeTuru.Tehlike, async () => await Calistir(DurumDegistirAsync));
        _btnDurum.Height = 50.Px();

        var liste = new Kart("Ürünler", _btnYeni, DxGrid.Arama(_grid, "Ürün ara"));
        _form.Diz(
            UiChrome.Alan("Ürün adı", _txtAd), UiChrome.Alan("Kategori", _cmbKategori),
            UiChrome.Yan(12, (0, UiChrome.Alan("Fiyat (₺)", _numFiyat)), (0, UiChrome.Alan("Stok adedi", _numStok))),
            UiChrome.Alan("Stok bu sayıya düşünce uyar", _numKritik),
            UiChrome.Bosluk(6), _btnKaydet, UiChrome.Bosluk(8), _btnDurum);
        Controls.Add(UiChrome.Alt(14,
            (46, UiChrome.AracSatiri([_kategori], kartDisi: true)),
            (0, UiChrome.Yan(14, (0, DxGrid.Sigan(liste, _grid)), (410, UiChrome.Sutun(_form))))));

        _kategori.Secildi += _ => Listele();
        _view.RowClick += (_, _) => FormuDoldur();
        Load += async (_, _) => await Calistir(YukleAsync);
        FormuTemizle();
    }

    private async Task YukleAsync()
    {
        _urunler = await _service.ListeleAsync(false);
        Listele();
    }

    private void Listele() =>
        DxGrid.Bind(_grid, _urunler.Where(u => _kategori.Secili == "" || u.Kategori == _kategori.Secili).Select(u => new
        {
            u.Id,
            Urun = u.Ad,
            Kategori = u.Kategori ?? "",
            Fiyat = u.BirimFiyat,
            Stok = u.StokAdedi,
            KritikSeviye = u.KritikStok,
            Durum = !u.Aktif ? "Satışta değil" : u.StokAdedi == 0 ? "Tükendi" : u.StokAdedi <= u.KritikStok ? "Azaldı" : "Yeterli"
        }).ToList(), secimsiz: true, "KritikSeviye", "Kategori");

    private void FormuDoldur()
    {
        _secili = _urunler.FirstOrDefault(x => x.Id == DxGrid.SeciliId(_view));
        if (_secili is not { } u) return;
        _form.Baslik("Ürünü Düzenle");
        _txtAd.Text = u.Ad;
        _cmbKategori.Text = u.Kategori ?? "";
        _numFiyat.Value = u.BirimFiyat;
        _numStok.Value = u.StokAdedi;
        _numKritik.Value = u.KritikStok;
        _btnDurum.Text = u.Aktif ? "Satıştan Kaldır" : "Yeniden Satışa Aç";
        _btnDurum.Visible = true;
    }

    private void FormuTemizle()
    {
        _secili = null;
        _form.Baslik("Yeni Ürün");
        _txtAd.Text = "";
        _cmbKategori.SelectedIndex = 0;
        _numFiyat.Value = _numStok.Value = 0;
        _numKritik.Value = 5;
        _btnDurum.Visible = false;
        DxGrid.SecimGoster(_view, false);
        _txtAd.Focus();
    }

    private async Task KaydetAsync()
    {
        var u = _secili is null ? new Urun() : await _service.GetirAsync(_secili.Id) ?? throw new BusinessException("Ürün bulunamadı.");
        u.Ad = _txtAd.Text.Trim();
        u.Kategori = _cmbKategori.Text.Trim();
        u.BirimFiyat = _numFiyat.Value;
        u.StokAdedi = (int)_numStok.Value;
        u.KritikStok = (int)_numKritik.Value;
        if (_secili is null) await _service.EkleAsync(u);
        else await _service.GuncelleAsync(u);
        await YukleAsync();
        FormuTemizle();
        Bildir($"{u.Ad} kaydedildi.");
    }

    private async Task DurumDegistirAsync()
    {
        if (_secili is null) return;
        var u = await _service.GetirAsync(_secili.Id) ?? throw new BusinessException("Ürün bulunamadı.");
        u.Aktif = !u.Aktif;
        await _service.GuncelleAsync(u);
        await YukleAsync();
        FormuTemizle();
        Bildir(u.Aktif ? $"{u.Ad} satışa açıldı." : $"{u.Ad} satıştan kaldırıldı.");
    }
}
