using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using HaliSaha.Business.Models;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Sohbet cevabını verilen genişliğe yerleştirir ve çizer: başlıklar kalın, tutarlar yeşil, saatler yuvarlak etiket.</summary>
public sealed partial class CevapYerlesimi
{
    private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
    private readonly List<(Rectangle Alan, string Metin, Font Yazi, Color Renk)> _yazilar = [];
    private readonly List<Rectangle> _etiketler = [];
    private readonly List<Rectangle> _noktalar = [];
    private readonly List<int> _cizgiler = [];

    /// <summary>İçeriğin gerçekten kapladığı alan.</summary>
    public Size Boy { get; private set; }

    [GeneratedRegex(@"\(|\d[\d.]*(?:,\d{2})?\s₺|\S+")]
    private static partial Regex Kelime();

    public CevapYerlesimi(string metin, int en, Color renk)
    {
        var satirlar = SohbetCevabi.Ayir(metin);
        var (normal, kalin) = (Tema.FontBody(11f), Tema.FontKalin(11f));
        var y = 0;
        for (var i = 0; i < satirlar.Count; i++)
        {
            var s = satirlar[i];
            var basliklilar = s.Baslik != "" && i > 0 && satirlar[i - 1].Baslik != "";
            if (basliklilar)
            {
                _cizgiler.Add(y + 11.Px());
                y += 23.Px();
            }
            else if (i > 0) y += (s.Madde && satirlar[i - 1].Madde ? 6 : 12).Px();

            if (s.Baslik != "") y = Yaz(s.Baslik, 0, y, en, kalin, Tema.OnCard) + (s.Saatler.Count > 0 ? 7 : 2).Px();
            if (s.Saatler.Count > 0) y = Etiketler(s.Saatler, y, en);
            else if (s.Madde && s.Baslik == "")
            {
                _noktalar.Add(new Rectangle(4.Px(), y + SatirBoyu(normal) / 2 - 3.Px(), 6.Px(), 6.Px()));
                y = Yaz(s.Metin, 20.Px(), y, en, normal, renk);
            }
            else y = Yaz(s.Metin, 0, y, en, normal, renk);
        }
        Boy = new Size(Boy.Width, y);
    }

    private static int SatirBoyu(Font yazi) => yazi.Height + 6.Px();
    private static int En(string metin, Font yazi) => TextRenderer.MeasureText(metin, yazi, Size.Empty, Bicim).Width;
    private void Genislet(int sag) => Boy = new Size(Math.Max(Boy.Width, sag), 0);

    /// <summary>Yazıyı kelime kelime dizer; tutarlar kalın ve yeşildir. Yazının altındaki y değerini döndürür.</summary>
    private int Yaz(string metin, int sol, int y, int en, Font yazi, Color renk)
    {
        var (x, boy, bosluk) = (sol, SatirBoyu(yazi), Math.Max(4.Px(), En("a a", yazi) - En("aa", yazi)));
        foreach (Match m in Kelime().Matches(metin))
        {
            var tutar = SohbetCevabi.FiyatDeseni().Match(m.Value) is { Success: true } f && f.Length == m.Length;
            var (font, ton) = tutar && renk == Tema.OnCard ? (Tema.FontKalin(yazi.Size), Tema.Primary) : (yazi, renk);
            var kelimeEni = En(m.Value, font);
            var ayri = m.Index > 0 && char.IsWhiteSpace(metin[m.Index - 1]);
            if (ayri) x += bosluk;
            if (ayri && x + kelimeEni > en) (x, y) = (sol, y + boy);
            _yazilar.Add((new Rectangle(x, y, kelimeEni + 2, boy), m.Value, font, ton));
            x += kelimeEni;
            Genislet(x);
        }
        return y + boy;
    }

    private int Etiketler(IReadOnlyList<CevapSaati> saatler, int y, int en)
    {
        var (saatYazi, fiyatYazi) = (Tema.FontLabel(10.5f), Tema.FontKalin(10.5f));
        var (x, boy, pay, ara) = (0, 36.Px(), 14.Px(), 8.Px());
        foreach (var s in saatler)
        {
            var (saatEni, fiyatEni) = (En(s.Saat, saatYazi), s.Fiyat == "" ? 0 : En(s.Fiyat, fiyatYazi) + 10.Px());
            var etiketEni = saatEni + fiyatEni + 2 * pay;
            if (x > 0 && x + etiketEni > en) (x, y) = (0, y + boy + ara);
            _etiketler.Add(new Rectangle(x, y, etiketEni, boy));
            _yazilar.Add((new Rectangle(x + pay, y, saatEni + 2, boy), s.Saat, saatYazi, Tema.OnCard));
            if (fiyatEni > 0) _yazilar.Add((new Rectangle(x + pay + saatEni + 10.Px(), y, fiyatEni, boy), s.Fiyat, fiyatYazi, Tema.Primary));
            x += etiketEni + ara;
            Genislet(x - ara);
        }
        return y + boy;
    }

    public void Ciz(Graphics g, Point konum, int en)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var zemin = new SolidBrush(Tema.SurfaceCardSubtle))
            foreach (var e in _etiketler)
                using (var yol = Simge.Yuvarlak(e with { X = e.X + konum.X, Y = e.Y + konum.Y }, e.Height / 2))
                    g.FillPath(zemin, yol);
        using (var nokta = new SolidBrush(Tema.MenuSimge))
            foreach (var n in _noktalar) g.FillEllipse(nokta, n.X + konum.X, n.Y + konum.Y, n.Width, n.Height);
        using (var cizgi = new Pen(Tema.Cizgi))
            foreach (var c in _cizgiler) g.DrawLine(cizgi, konum.X, konum.Y + c, konum.X + en, konum.Y + c);
        foreach (var (alan, metin, yazi, renk) in _yazilar)
            TextRenderer.DrawText(g, metin, yazi, alan with { X = alan.X + konum.X, Y = alan.Y + konum.Y }, renk, Bicim | TextFormatFlags.VerticalCenter);
    }
}
