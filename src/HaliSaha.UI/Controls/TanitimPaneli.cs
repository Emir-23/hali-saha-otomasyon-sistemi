using System.Drawing.Drawing2D;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Giriş ekranının sol yanı: kuş bakışı saha çizimi ve uygulama adı.</summary>
public class TanitimPaneli : Control
{
    public TanitimPaneli() =>
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var serit = Height / 10f;
        for (var i = 0; i < 10; i++)
        {
            using var cim = new SolidBrush(i % 2 == 0 ? Color.FromArgb(0x11, 0x7D, 0x4B) : Color.FromArgb(0x16, 0x89, 0x54));
            g.FillRectangle(cim, 0, i * serit, Width, serit + 1);
        }

        using var kalem = new Pen(Color.FromArgb(120, 255, 255, 255), 2.Px());
        var s = Rectangle.Inflate(ClientRectangle, -24.Px(), -24.Px());
        var orta = s.Y + s.Height / 2;
        var cap = s.Width / 3;
        var (kaleEn, kaleBoy) = (s.Width / 2, s.Height / 8);
        g.DrawRectangle(kalem, s);
        g.DrawLine(kalem, s.X, orta, s.Right, orta);
        g.DrawEllipse(kalem, s.X + (s.Width - cap) / 2, orta - cap / 2, cap, cap);
        g.DrawRectangle(kalem, s.X + (s.Width - kaleEn) / 2, s.Y, kaleEn, kaleBoy);
        g.DrawRectangle(kalem, s.X + (s.Width - kaleEn) / 2, s.Bottom - kaleBoy, kaleEn, kaleBoy);

        using var golge = new LinearGradientBrush(new Rectangle(0, Height / 2, Width, Height / 2 + 1), Color.Transparent, Color.FromArgb(210, 8, 24, 14), 90f);
        g.FillRectangle(golge, 0, Height / 2 + 1, Width, Height / 2);
        foreach (var (metin, y) in new[] { ("Halı Saha", 186), ("Otomasyon Sistemi", 146) })
            TextRenderer.DrawText(g, metin, Tema.FontDisplay(23f), new Rectangle(40.Px(), Height - y.Px(), Width - 60.Px(), 60.Px()), Color.White, TextFormatFlags.Left | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "Rezervasyon, kasa ve ürün satışı tek yerde.", Tema.FontBody(11f),
            new Rectangle(40.Px(), Height - 90.Px(), Width - 60.Px(), 56.Px()), Color.FromArgb(0xD5, 0xE6, 0xDB), TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
    }
}
