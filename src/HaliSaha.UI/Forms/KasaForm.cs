using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Kasa: dönem özeti, para hareketleri, rezervasyon ödemesi ve gelir/gider kaydı.</summary>
public class KasaForm : SayfaForm
{
    private readonly IKasaService _kasaService;
    private readonly IRezervasyonService _rezervasyonService;

    private readonly SecimCubugu<Donem> _donem = new(DonemUzantilari.Secenekler(Donem.Bugun, Donem.Dun, Donem.BuHafta, Donem.BuAy));
    private readonly DateEdit _dtBas = new();
    private readonly DateEdit _dtBit = new();
    private readonly BilgiKarti _toplam = new("Toplam", Simge.Kasa), _nakit = new("Nakit", Simge.Lira),
        _kart = new("Kart", Simge.Kart), _havale = new("Havale", Simge.Degisim);
    private readonly GridControl _grid;
    private readonly GridView _view;

    private readonly SearchLookUpEdit _cmbRez = new();
    private readonly SpinEdit _numTutar = ParaKutusu();
    private readonly SecimCubugu<OdemeTipi> _odemeTipi = new(
        [("Nakit", OdemeTipi.Nakit), ("Kart", OdemeTipi.Kart), ("Havale", OdemeTipi.Havale)], esit: true);
    private readonly SimpleButton _btnTahsil;

    private readonly SecimCubugu<bool> _hareketTuru = new([("Gider", true), ("Gelir", false)], esit: true);
    private readonly SpinEdit _numHareket = ParaKutusu();
    private readonly TextEdit _txtAciklama = new();
    private bool _tarihYaziliyor;

    public KasaForm(IKasaService kasaService, IRezervasyonService rezervasyonService)
    {
        _kasaService = kasaService;
        _rezervasyonService = rezervasyonService;
        (_grid, _view) = DxGrid.Olustur("Bu dönemde para hareketi yok.", Simge.Kasa);
        _btnTahsil = UiChrome.Dugme("Ödemeyi Kaydet", DugmeTuru.Ana, async () => await Calistir(TahsilAsync, _btnTahsil), Simge.Onay);
        _btnTahsil.Height = 50.Px();
        var btnHareket = UiChrome.Dugme("Gelir / Gider Kaydet", DugmeTuru.Ikincil, async () => await Calistir(HareketKaydetAsync), Simge.Arti);
        btnHareket.Height = 50.Px();
        _txtAciklama.Properties.NullValuePrompt = "Örn. Elektrik faturası";
        foreach (var d in new[] { _dtBas, _dtBit })
        {
            d.EditValueChanged += async (_, _) =>
            {
                if (_tarihYaziliyor) return;
                _donem.SecimiKaldir();
                await Calistir(HareketleriYukleAsync);
            };
        }

        var tire = new Etiket { Text = "–", Width = 12.Px(), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Tema.OnSurfaceMuted };
        var liste = new Kart("Para Hareketleri", DxGrid.Arama(_grid, "Müşteri veya açıklama ara"));
        var odeme = new Kart("Rezervasyon Ödemesi Al").Diz(
            UiChrome.Alan("Ödemesi bekleyen rezervasyon", _cmbRez),
            UiChrome.Alan("Alınan tutar (₺)", _numTutar),
            UiChrome.Alan("Ödeme türü", _odemeTipi), UiChrome.Bosluk(6), _btnTahsil);
        var hareket = new Kart("Gelir / Gider Ekle").Diz(
            _hareketTuru, UiChrome.Bosluk(8),
            UiChrome.Alan("Tutar (₺)", _numHareket),
            UiChrome.Alan("Açıklama", _txtAciklama), UiChrome.Bosluk(6), btnHareket);

        var (bas, bit) = (UiChrome.Kutu(_dtBas, 160), UiChrome.Kutu(_dtBit, 160));
        var arac = UiChrome.AracSatiri([_donem], [bas, tire, bit], kartDisi: true);
        arac.SizeChanged += (_, _) =>
        {
            tire.Visible = arac.Width >= 760.Px();
            bas.Width = bit.Width = (tire.Visible ? 160 : 112).Px();
            foreach (var d in new[] { _dtBas, _dtBit })
            {
                d.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                d.Properties.DisplayFormat.FormatString = tire.Visible ? "dd.MM.yyyy" : "dd.MM.yy";
            }
        };
        var sol = UiChrome.Alt(14,
            (46, arac),
            (146, UiChrome.Yan(14, (0, _toplam), (0, _nakit), (0, _kart), (0, _havale))),
            (0, DxGrid.Sigan(liste, _grid)));
        Controls.Add(UiChrome.Yan(14, (0, sol), (410, UiChrome.Sutun(odeme, hareket))));

        _donem.Secildi += async d => { TarihYaz(d); await Calistir(HareketleriYukleAsync); };
        _cmbRez.EditValueChanged += (_, _) => TutarYaz();
        TarihYaz(Donem.Bugun);
        Load += async (_, _) => await Calistir(async () =>
        {
            await BekleyenleriYukleAsync();
            if (Parametre is int id) _cmbRez.EditValue = id;
            await HareketleriYukleAsync();
        });
    }

    private sealed record Bekleyen(int Id, string Gun, string Saat, string Saha, string Musteri, decimal Kalan)
    {
        public string Ozet => $"{Musteri} – {Gun} {Saat}";
    }

    private static SpinEdit ParaKutusu()
    {
        var s = new SpinEdit();
        s.Properties.MaxValue = 1_000_000;
        s.Properties.IsFloatValue = true;
        s.Properties.EditMask = "n2";
        s.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Custom;
        s.Properties.DisplayFormat.FormatString = "#,##0.##";
        s.Properties.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        return s;
    }

    private void TarihYaz(Donem donem)
    {
        _tarihYaziliyor = true;
        (_dtBas.DateTime, _dtBit.DateTime) = donem.Aralik();
        _tarihYaziliyor = false;
    }

    private void TutarYaz()
    {
        var secili = (_cmbRez.Properties.DataSource as List<Bekleyen>)?.FirstOrDefault(x => x.Id.Equals(_cmbRez.EditValue));
        _numTutar.Value = secili?.Kalan ?? 0;
        _btnTahsil.Enabled = secili is not null;
    }

    /// <summary>Son iki ayın ve ileri tarihli maçların ödenmemiş olanları; bugüne en yakın olan üstte.</summary>
    private async Task BekleyenleriYukleAsync()
    {
        var bugun = DateTime.Today;
        var liste = await _rezervasyonService.AralikListeleAsync(bugun.AddMonths(-2), bugun.AddMonths(2));
        _cmbRez.Properties.DataSource = liste
            .Where(r => r.Durum != RezervasyonDurumu.Iptal && r.KalanTutar > 0)
            .OrderBy(r => Math.Abs((r.Tarih - bugun).Days)).ThenBy(r => r.BaslangicSaati)
            .Select(r => new Bekleyen(r.Id, Metin.Gun(r.Tarih), Metin.Saat(r.BaslangicSaati), r.Saha.Ad, r.Musteri.AdSoyad, r.KalanTutar))
            .ToList();
        _cmbRez.Properties.ValueMember = "Id";
        _cmbRez.Properties.DisplayMember = "Ozet";
        _cmbRez.Properties.NullText = "Rezervasyon seçin";
        _cmbRez.Properties.PopupFormSize = new Size(620.Px(), 360.Px());
        var g = _cmbRez.Properties.View;
        g.Columns.Clear();
        foreach (var (alan, ad) in new[] { ("Gun", "Gün"), ("Saat", "Saat"), ("Saha", "Saha"), ("Musteri", "Müşteri"), ("Kalan", "Kalan Borç") })
            g.Columns.AddVisible(alan, ad);
        g.Columns["Kalan"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Custom;
        g.Columns["Kalan"].DisplayFormat.FormatString = "#,##0.## ₺";
        TutarYaz();
    }

    private async Task HareketleriYukleAsync()
    {
        var (bas, bit) = (_dtBas.DateTime.Date, _dtBit.DateTime.Date);
        var odemeler = await _kasaService.ListeleAsync(bas, bit);
        var satirlar = odemeler.Select(o => new
        {
            Zaman = o.OdemeTarihi.ToString(bas == bit ? "HH:mm" : "d MMM HH:mm", Metin.Tr),
            Kaynak = o.RezervasyonId != null ? $"Rezervasyon – {o.Rezervasyon?.Saha?.Ad}"
                : o.SatisId != null ? "Ürün satışı" : o.Tutar < 0 ? "Gider" : "Gelir",
            Musteri = o.Rezervasyon?.Musteri?.AdSoyad ?? o.Satis?.Musteri?.AdSoyad ?? "",
            Aciklama = o.SatisId != null ? "" : o.Aciklama ?? "",
            Tip = Metin.Odeme(o.OdemeTipi),
            o.Tutar
        }).ToList();
        DxGrid.Bind(_grid, satirlar, secimsiz: true,
            satirlar.All(s => s.Aciklama == "") ? ["Aciklama", "Tip"] : ["Tip"]);

        var gelir = odemeler.Where(x => x.Tutar > 0).Sum(x => x.Tutar);
        _toplam.Goster(Metin.Para(odemeler.Sum(x => x.Tutar)), $"Gelir {Metin.Para(gelir)}  •  Gider {Metin.Para(gelir - odemeler.Sum(x => x.Tutar))}");
        foreach (var (kart, tip) in new[] { (_nakit, OdemeTipi.Nakit), (_kart, OdemeTipi.Kart), (_havale, OdemeTipi.Havale) })
        {
            var olanlar = odemeler.Where(x => x.OdemeTipi == tip).ToList();
            kart.Goster(Metin.Para(olanlar.Sum(x => x.Tutar)), $"{olanlar.Count} işlem");
        }
    }

    private async Task TahsilAsync()
    {
        if (_cmbRez.EditValue is not int id) throw new BusinessException("Önce rezervasyon seçin.");
        var tutar = _numTutar.Value;
        await _kasaService.RezervasyonOdemesiAlAsync(id, tutar, _odemeTipi.Secili, Oturum.AktifKullanici?.Id);
        _cmbRez.EditValue = null;
        await BekleyenleriYukleAsync();
        await HareketleriYukleAsync();
        Bildir($"Ödeme kaydedildi: {Metin.Para(tutar)}");
    }

    private async Task HareketKaydetAsync()
    {
        var gider = _hareketTuru.Secili;
        await _kasaService.ManuelHareketKaydetAsync(_numHareket.Value, OdemeTipi.Nakit, _txtAciklama.Text, Oturum.AktifKullanici?.Id, gider);
        _numHareket.Value = 0;
        _txtAciklama.Text = "";
        await HareketleriYukleAsync();
        Bildir(gider ? "Gider kaydedildi." : "Gelir kaydedildi.");
    }
}
