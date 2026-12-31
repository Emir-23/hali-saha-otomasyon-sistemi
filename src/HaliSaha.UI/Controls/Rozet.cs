using System.Drawing.Drawing2D;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

public enum RozetTuru { Yesil, Sari, Kirmizi, Gri }

/// <summary>Kısa durum bilgisi: "Boş", "Maçta", "Bağlı" gibi.</summary>
public class Rozet : Control
{
    private RozetTuru _tur;

    public Rozet(string metin = "", RozetTuru tur = RozetTuru.Gri)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                 | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Tema.FontKalin(9f);
        Goster(metin, tur);
    }

    public void Goster(string metin, RozetTuru tur)
    {
        _tur = tur;
        Text = metin;
        Size = new Size(TextRenderer.MeasureText(metin, Font).Width + 14.Px(), 26.Px());
        Invalidate();
    }

    public static (Color Zemin, Color Yazi) Renk(RozetTuru tur) => tur switch
    {
        RozetTuru.Yesil => (Tema.YesilZemin, Tema.YesilYazi),
        RozetTuru.Sari => (Tema.SariZemin, Tema.SariYazi),
        RozetTuru.Kirmizi => (Tema.KirmiziZemin, Tema.KirmiziYazi),
        _ => (Tema.GriZemin, Tema.GriYazi)
    };

    /// <summary>Çizelge ve takvimdeki dolu saatlerin rengi: ödenen koyu yeşil, bekleyen sarı.</summary>
    public static (Color Zemin, Color Yazi) BlokRengi(RozetTuru tur) => tur switch
    {
        RozetTuru.Yesil => (Tema.Primary, Color.White),
        RozetTuru.Sari => (Color.FromArgb(0xFF, 0xE0, 0x9C), Tema.SariYazi),
        RozetTuru.Gri => (Color.FromArgb(0xD6, 0xDF, 0xDA), Color.FromArgb(0x3A, 0x47, 0x40)),
        _ => Renk(tur)
    };

    protected override void OnPaint(PaintEventArgs e) =>
        Ciz(e.Graphics, new Rectangle(0, (Height - 26.Px()) / 2, Width - 1, 25.Px()), Text, Font, _tur);

    public static void Ciz(Graphics g, Rectangle r, string metin, Font yazi, RozetTuru tur)
    {
        var (zemin, renk) = Renk(tur);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var yol = Simge.Yuvarlak(r, r.Height / 2))
        using (var firca = new SolidBrush(zemin))
            g.FillPath(firca, yol);
        TextRenderer.DrawText(g, metin, yazi, r, renk, zemin,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}
