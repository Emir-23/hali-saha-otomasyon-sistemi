using System.Drawing.Drawing2D;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Kuş bakışı saha çizimi. Alan enine göre uzunsa saha dik çizilir; çizgiler gerçek saha oranını korur.</summary>
public static class SahaResmi
{
    public static void Ciz(Graphics g, Rectangle r, int yaricap, bool soluk = false)
    {
        var durum = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var yol = Simge.Yuvarlak(r, yaricap)) g.SetClip(yol, CombineMode.Intersect);
        if (r.Height > r.Width)
        {
            g.TranslateTransform(r.Right, r.Y);
            g.RotateTransform(90);
            r = new Rectangle(0, 0, r.Height, r.Width);
        }
        var (koyu, acik) = soluk ? (Color.FromArgb(0xCF, 0xD9, 0xD4), Color.FromArgb(0xD8, 0xE1, 0xDC)) : (Color.FromArgb(0x14, 0x84, 0x50), Color.FromArgb(0x1A, 0x91, 0x59));
        var serit = r.Width / 9f;
        for (var i = 0; i < 9; i++)
        {
            using var cim = new SolidBrush(i % 2 == 0 ? koyu : acik);
            g.FillRectangle(cim, r.X + i * serit, r.Y, serit + 1, r.Height);
        }

        var boy = Math.Min(r.Height, r.Width * 2 / 3);
        using var kalem = new Pen(Color.FromArgb(soluk ? 170 : 150, 255, 255, 255), Math.Max(1.5f, boy / 80f));
        var s = Rectangle.Inflate(new Rectangle(r.X, r.Y + (r.Height - boy) / 2, r.Width, boy), -boy / 9, -boy / 9);
        var orta = s.X + s.Width / 2;
        var cap = s.Height * 2 / 5;
        var (kaleEn, kaleBoy) = (s.Width / 9, s.Height / 2);
        g.DrawRectangle(kalem, s);
        g.DrawLine(kalem, orta, s.Y, orta, s.Bottom);
        g.DrawEllipse(kalem, orta - cap / 2, s.Y + (s.Height - cap) / 2, cap, cap);
        g.DrawRectangle(kalem, s.X, s.Y + (s.Height - kaleBoy) / 2, kaleEn, kaleBoy);
        g.DrawRectangle(kalem, s.Right - kaleEn, s.Y + (s.Height - kaleBoy) / 2, kaleEn, kaleBoy);
        g.Restore(durum);
    }
}

/// <summary>Sahayı çizimi, ücreti, çalışma saati ve durumuyla gösteren, seçilebilen kart.</summary>
public class SahaKarti : Control
{
    private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
    private readonly Saha _saha;
    private readonly bool _ayrintili;
    private bool _uzerinde, _secili;

    /// <param name="ayrintili">true: açıklama, çalışma saati ve durum da görünür (halı saha sahibinin ekranı).</param>
    public SahaKarti(Saha saha, bool ayrintili, Action tikla)
    {
        (_saha, _ayrintili) = (saha, ayrintili);
        Text = saha.Ad;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Click += (_, _) => tikla();
        MouseEnter += (_, _) => { _uzerinde = true; Invalidate(); };
        MouseLeave += (_, _) => { _uzerinde = false; Invalidate(); };
    }

    public int SahaId => _saha.Id;

    public void Isaretle(bool secili)
    {
        _secili = secili;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var sayfa = Parent?.BackColor ?? Tema.Surface;
        // Sayfada beyaz gölgeli kart, beyaz kartın içinde açık gri kutu olarak görünür.
        using (var yol = sayfa == Tema.SurfaceCard ? IcKutu(g) : Tema.KartZemini(g, Size, sayfa, _secili ? Tema.YesilZemin : Tema.SurfaceCard))
        using (var kalem = new Pen(_secili ? Tema.Primary : _uzerinde ? Color.FromArgb(0x9F, 0xCF, 0xB6) : Color.Transparent, 2.Px()))
            g.DrawPath(kalem, yol);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        var ic = Rectangle.Inflate(ClientRectangle, -(sayfa == Tema.SurfaceCard ? 12 : 20).Px(), -(sayfa == Tema.SurfaceCard ? 12 : 18).Px());
        var dar = Width < 250.Px();
        var altBoy = (_ayrintili ? 128 : dar ? 76 : 54).Px();
        var resim = new Rectangle(ic.X, ic.Y, ic.Width, ic.Height - altBoy);
        SahaResmi.Ciz(g, resim, 13.Px(), soluk: !_saha.Aktif);

        var (sol, en) = (ic.X + 4.Px(), ic.Width - 8.Px());
        var ust = resim.Bottom + 12.Px();
        var ad = Tema.FontHeadline(13f);
        var ucret = Metin.Para(_saha.SaatlikUcret) + " / saat";
        var ince = Tema.FontBody(10.5f);
        TextRenderer.DrawText(g, _saha.Ad, dar ? Tema.Sigan(_saha.Ad, ad, en, 9.5f) : ad, new Rectangle(sol, ust, en, 28.Px()), Tema.OnCard, Bicim);
        if (!_ayrintili)
        {
            if (dar)
            {
                TextRenderer.DrawText(g, ucret, ince, new Rectangle(sol, ust + 28.Px(), en, 24.Px()), Tema.YesilYazi, Bicim);
                return;
            }
            var ucretEn = TextRenderer.MeasureText(ucret, Tema.FontLabel(10.5f)).Width;
            TextRenderer.DrawText(g, ucret, Tema.FontLabel(10.5f), new Rectangle(ic.Right - ucretEn - 2.Px(), ust + 3.Px(), ucretEn, 26.Px()), Tema.YesilYazi, Bicim | TextFormatFlags.Right);
            return;
        }

        var durum = _saha.Aktif ? "Açık" : "Kapalı";
        var rozet = Tema.FontLabel(9f);
        var rozetEn = TextRenderer.MeasureText(durum, rozet).Width + 16.Px();
        Rozet.Ciz(g, new Rectangle(ic.Right - rozetEn - 2.Px(), ust + 1.Px(), rozetEn, 25.Px()), durum, rozet, Metin.DurumRengi(durum));
        TextRenderer.DrawText(g, _saha.Aciklama ?? "", ince, new Rectangle(sol, ust + 32.Px(), en, 24.Px()), Tema.OnCardMuted, Bicim);
        TextRenderer.DrawText(g, ucret, Tema.FontHeadline(12f), new Rectangle(sol, ic.Bottom - 34.Px(), en, 28.Px()), Tema.OnCard, Bicim | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, Metin.SaatAraligi(_saha.AcilisSaati, _saha.KapanisSaati), ince, new Rectangle(sol, ic.Bottom - 34.Px(), en, 28.Px()), Tema.OnCardMuted, Bicim | TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
    }

    private GraphicsPath IcKutu(Graphics g)
    {
        g.Clear(Tema.SurfaceCard);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var yol = Simge.Yuvarlak(new Rectangle(1, 1, Width - 3, Height - 3), 18.Px());
        using var firca = new SolidBrush(_secili ? Tema.YesilZemin : Tema.SurfaceCardSubtle);
        g.FillPath(firca, yol);
        return yol;
    }
}
