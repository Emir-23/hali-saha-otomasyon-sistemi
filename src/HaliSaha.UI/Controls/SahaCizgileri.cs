using System.Drawing.Drawing2D;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Yeşil kartların arkasındaki saha çizgileri.</summary>
public static class SahaCizgileri
{
    /// <summary>Kartın sağından taşan, yarı saydam saha çizgileri.</summary>
    public static void Ciz(Graphics g, Size boy)
    {
        var durum = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var kart = Simge.Yuvarlak(Tema.KartAlani(boy), Tema.KartKosesi)) g.SetClip(kart, CombineMode.Intersect);
        using var kalem = new Pen(Color.FromArgb(56, 255, 255, 255), 2.Px());
        var h = Math.Max(Math.Min(boy.Height * 0.8f, 300.Px()), boy.Height * 0.6f);
        var s = new RectangleF(boy.Width - h * (boy.Width > 3 * boy.Height ? 1.25f : boy.Width < 340.Px() ? 0.4f : 0.75f), (boy.Height - h) / 2f, h * 1.6f, h);
        var (kaleEn, kaleBoy, cap) = (s.Width * 0.15f, s.Height * 0.5f, s.Height * 0.36f);
        g.DrawRectangle(kalem, s.X, s.Y, s.Width, s.Height);
        g.DrawRectangle(kalem, s.X, s.Y + (s.Height - kaleBoy) / 2, kaleEn, kaleBoy);
        g.DrawRectangle(kalem, s.X, s.Y + s.Height * 0.39f, kaleEn * 0.4f, s.Height * 0.22f);
        g.DrawLine(kalem, s.X + s.Width / 2, s.Y, s.X + s.Width / 2, s.Bottom);
        g.DrawEllipse(kalem, s.X + (s.Width - cap) / 2, s.Y + (s.Height - cap) / 2, cap, cap);
        g.Restore(durum);
    }
}
