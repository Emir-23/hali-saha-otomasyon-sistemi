using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using HaliSaha.Business.Models;

namespace HaliSaha.UI.Reports;

/// <summary>Gelir ve doluluk raporu (DevExpress XtraReport). PDF ve Excel'e aktarılır.</summary>
public class IsletmeRaporu : XtraReport
{
    private const float Genislik = 650f;
    private readonly DetailBand _govde = new() { HeightF = 0 };
    private float _y;

    public IsletmeRaporu(string tesis, DonemAnalizOzeti ozet, decimal tahsilat, decimal acikBakiye,
        IEnumerable<(DateTime Gun, decimal Tutar)> gunlukTahsilat)
    {
        DisplayName = "Gelir ve Doluluk Raporu";
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(80, 80, 70, 70);
        Font = new DXFont("Segoe UI", 9.5f);
        var alt = new PageFooterBand { HeightF = 25 };
        alt.Controls.Add(new XRPageInfo
        {
            BoundsF = new RectangleF(0, 0, Genislik, 20),
            TextFormatString = "Sayfa {0} / {1}",
            TextAlignment = TextAlignment.MiddleRight
        });
        Bands.AddRange([new TopMarginBand(), _govde, alt, new BottomMarginBand()]);

        Baslik(tesis, 18, 34);
        Baslik($"Gelir ve Doluluk Raporu  •  {ozet.Baslangic:dd.MM.yyyy} – {ozet.Bitis:dd.MM.yyyy}", 11, 30);

        Tablo("Özet", ["Gösterge", "Değer"],
        [
            ["Rezervasyon sayısı", $"{ozet.ToplamRezervasyon} (iptal: {ozet.IptalSayisi})"],
            ["Rezervasyon geliri", Para(ozet.RezervasyonGeliri)],
            ["Ürün satışı", Para(ozet.UrunSatisGeliri)],
            ["Toplam gelir", Para(ozet.ToplamGelir)],
            ["Tahsil edilen", Para(tahsilat)],
            ["Açık bakiye", Para(acikBakiye)]
        ]);
        Tablo("Saha Doluluğu", ["Saha", "Doluluk", "Dolu / Toplam Saat"],
            ozet.SahaOzetleri.Select(s => new[]
                { s.SahaAdi, $"%{s.DolulukYuzdesi:0.#}", $"{s.DoluSlot} / {s.ToplamSlot}" }));
        Tablo("En Çok Satan Ürünler", ["Ürün", "Adet", "Ciro"],
            ozet.CokSatanUrunler.Select(u => new[] { u.UrunAdi, u.Adet.ToString(), Para(u.Ciro) }));
        Tablo("Günlük Tahsilat", ["Gün", "Tutar"],
            gunlukTahsilat.Where(g => g.Tutar > 0).Select(g => new[] { $"{g.Gun:dd.MM.yyyy}", Para(g.Tutar) }));
        _govde.HeightF = _y;
    }

    private static string Para(decimal tutar) => $"{tutar:N2} ₺";

    private void Baslik(string metin, float punto, float yukseklik)
    {
        _govde.Controls.Add(new XRLabel
        {
            Text = metin,
            BoundsF = new RectangleF(0, _y, Genislik, yukseklik),
            Font = new DXFont("Segoe UI", punto, DXFontStyle.Bold),
            TextAlignment = TextAlignment.MiddleLeft
        });
        _y += yukseklik;
    }

    private void Tablo(string baslik, string[] sutunlar, IEnumerable<string[]> satirlar)
    {
        _y += 14;
        Baslik(baslik, 12, 28);
        var liste = satirlar.ToList();
        if (liste.Count == 0)
            liste.Add(["Bu dönemde kayıt yok.", .. Enumerable.Repeat("", sutunlar.Length - 1)]);

        var tablo = new XRTable { BoundsF = new RectangleF(0, _y, Genislik, 24 * (liste.Count + 1)) };
        tablo.BeginInit();
        tablo.Rows.Add(Satir(sutunlar, true));
        foreach (var s in liste) tablo.Rows.Add(Satir(s, false));
        tablo.EndInit();
        _govde.Controls.Add(tablo);
        _y += tablo.HeightF;
    }

    private static XRTableRow Satir(string[] degerler, bool ustSatir)
    {
        var satir = new XRTableRow { HeightF = 24 };
        for (var i = 0; i < degerler.Length; i++)
            satir.Cells.Add(new XRTableCell
            {
                Text = degerler[i],
                Weight = i == 0 ? 2 : 1,
                Padding = new PaddingInfo(6, 6, 0, 0),
                TextAlignment = i == 0 ? TextAlignment.MiddleLeft : TextAlignment.MiddleRight,
                Borders = BorderSide.Bottom,
                BorderColor = Color.FromArgb(0xD5, 0xDB, 0xD8),
                BackColor = ustSatir ? Color.FromArgb(0xE8, 0xF3, 0xEC) : Color.Transparent,
                Font = new DXFont("Segoe UI", 9.5f, ustSatir ? DXFontStyle.Bold : DXFontStyle.Regular)
            });
        return satir;
    }
}
