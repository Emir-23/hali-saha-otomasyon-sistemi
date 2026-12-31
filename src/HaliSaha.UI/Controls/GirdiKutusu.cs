using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Yazı kutularının yuvarlak köşeli çerçevesi. İçindeki DevExpress kutusu kenarlıksızdır; odaktayken çerçeve yeşil görünür.</summary>
public class GirdiKutusu : Panel
{
    private readonly BaseEdit _kutu;

    public GirdiKutusu(BaseEdit kutu)
    {
        _kutu = kutu;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Margin = Padding.Empty;
        Height = 46.Px();
        BackColor = Tema.SurfaceCardSubtle;
        kutu.Properties.BorderStyle = BorderStyles.NoBorder;
        kutu.Properties.Appearance.BackColor = kutu.Properties.AppearanceFocused.BackColor = Tema.SurfaceCardSubtle;
        kutu.Properties.Appearance.Options.UseBackColor = kutu.Properties.AppearanceFocused.Options.UseBackColor = true;
        kutu.Properties.Appearance.Font = Tema.FontBody(11f);
        kutu.Properties.Appearance.Options.UseFont = true;
        if (kutu is MemoEdit memo) memo.Properties.ScrollBars = ScrollBars.None;
        kutu.Dock = DockStyle.None;
        Controls.Add(kutu);
        kutu.GotFocus += (_, _) => Invalidate();
        kutu.Enter += (_, _) => Invalidate();
        kutu.Leave += (_, _) => Invalidate();
        Click += (_, _) => kutu.Focus();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var en = Math.Max(10, Width - (_kutu is ButtonEdit ? 18 : 26).Px());
        if (_kutu is MemoEdit) _kutu.Bounds = new Rectangle(13.Px(), 10.Px(), en, Height - 18.Px());
        else _kutu.Bounds = new Rectangle(13.Px(), (Height - _kutu.Height) / 2, en, _kutu.Height);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.SurfaceCard);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = Simge.Yuvarlak(new Rectangle(1, 1, Width - 3, Height - 3), 13.Px());
        using var firca = new SolidBrush(BackColor);
        g.FillPath(firca, yol);
        using var kalem = new Pen(ContainsFocus ? Tema.Primary : Tema.Vurgu, ContainsFocus ? 2.Px() : 1);
        g.DrawPath(kalem, yol);
    }
}
