using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Sohbetin yazı kutusu: hap biçiminde beyaz çerçeve, içinde yuvarlak gönder düğmesi.</summary>
public class MesajKutusu : Panel
{
    private readonly TextEdit _yazi;
    private readonly SimpleButton _gonder;

    public MesajKutusu(TextEdit yazi, SimpleButton gonder)
    {
        (_yazi, _gonder) = (yazi, gonder);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Margin = Padding.Empty;
        Height = 62.Px();
        BackColor = Tema.SurfaceCard;
        yazi.Properties.BorderStyle = BorderStyles.NoBorder;
        yazi.Properties.Appearance.BackColor = yazi.Properties.AppearanceFocused.BackColor = Tema.SurfaceCard;
        yazi.Properties.Appearance.Options.UseBackColor = yazi.Properties.AppearanceFocused.Options.UseBackColor = true;
        yazi.Properties.Appearance.Font = Tema.FontBody(11.5f);
        yazi.Properties.Appearance.Options.UseFont = true;
        Controls.Add(yazi);
        Controls.Add(gonder);
        yazi.Enter += (_, _) => Invalidate();
        yazi.Leave += (_, _) => Invalidate();
        Click += (_, _) => yazi.Focus();
        Cursor = Cursors.IBeam;
    }

    private Rectangle Cerceve => new(5.Px(), 3.Px(), Width - 10.Px() - 1, Height - 10.Px() - 1);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var c = Cerceve;
        var cap = c.Height - 16.Px(); // Kare düğmenin köşeleri de hapın yuvarlak ucunun içinde kalır
        _gonder.Bounds = new Rectangle(c.Right - cap - 8.Px(), c.Y + (c.Height - cap) / 2, cap, cap);
        _yazi.Bounds = new Rectangle(c.X + 22.Px(), c.Y + (c.Height - _yazi.Height) / 2, Math.Max(10, _gonder.Left - c.X - 34.Px()), _yazi.Height);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var c = Cerceve;
        for (var i = 5.Px(); i > 0; i--)
        {
            using var golge = Simge.Yuvarlak(Rectangle.Inflate(c, i, i) with { Y = c.Y - i + 3.Px() }, c.Height / 2 + i);
            using var iz = new SolidBrush(Color.FromArgb(3, 0x14, 0x28, 0x1E));
            g.FillPath(iz, golge);
        }
        using var yol = Simge.Yuvarlak(c, c.Height / 2);
        using var firca = new SolidBrush(BackColor);
        g.FillPath(firca, yol);
        using var kalem = new Pen(ContainsFocus ? Tema.Primary : Tema.Vurgu, ContainsFocus ? 1.5f.Px() : 1f);
        g.DrawPath(kalem, yol);
    }
}
