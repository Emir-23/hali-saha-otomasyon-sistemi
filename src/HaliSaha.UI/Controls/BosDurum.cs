using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Gösterilecek kayıt yokken ne yapılacağını söyleyen alan.</summary>
public class BosDurum : Control
{
    private readonly string _simge;

    public BosDurum(string simge, string metin)
    {
        _simge = simge;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Dock = DockStyle.Fill;
        Font = Tema.FontBody();
        Text = metin;
    }

    protected override void OnPaint(PaintEventArgs e) => Ciz(e.Graphics, ClientRectangle, _simge, Text, Font);

    public static void Ciz(Graphics g, Rectangle alan, string simge, string metin, Font yazi)
    {
        var boy = 32.Px();
        var ust = alan.Y + Math.Max(8.Px(), alan.Height / 2 - 48.Px());
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Simge.Ciz(g, simge, new Rectangle(alan.X + (alan.Width - boy) / 2, ust, boy, boy), Color.FromArgb(0xA3, 0xB3, 0xAA));
        TextRenderer.DrawText(g, metin, yazi,
            new Rectangle(alan.X + 12.Px(), ust + boy + 10.Px(), alan.Width - 24.Px(), 60.Px()), Tema.OnCardMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}
