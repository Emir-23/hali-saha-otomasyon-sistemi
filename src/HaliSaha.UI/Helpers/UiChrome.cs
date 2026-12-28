using DevExpress.XtraEditors;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Helpers;

public static class UiChrome
{
    public static PanelControl TopBar(string left, string right)
    {
        var bar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 48,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(24, 0, 24, 0)
        };
        bar.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        bar.Appearance.Options.UseBackColor = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = NightPitchTheme.SurfacePanel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        layout.Controls.Add(MakeChromeLabel(left, ContentAlignment.MiddleLeft, NightPitchTheme.OnSurface, 9.5f), 0, 0);
        layout.Controls.Add(MakeChromeLabel(right, ContentAlignment.MiddleRight, NightPitchTheme.OnSurfaceMuted, 9f), 1, 0);
        bar.Controls.Add(layout);
        return bar;
    }

    public static PanelControl BottomBar(string left, string right)
    {
        var bar = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(20, 0, 20, 0)
        };
        bar.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        bar.Appearance.Options.UseBackColor = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = NightPitchTheme.SurfacePanel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        layout.Controls.Add(MakeChromeLabel(left, ContentAlignment.MiddleLeft, NightPitchTheme.OnSurfaceMuted, 8.5f), 0, 0);
        layout.Controls.Add(MakeChromeLabel(right, ContentAlignment.MiddleRight, NightPitchTheme.OnSurfaceMuted, 8.5f), 1, 0);
        bar.Controls.Add(layout);
        return bar;
    }

    public static Panel CenterCard(Control card)
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
        host.Controls.Add(card);
        host.Resize += (_, _) =>
        {
            card.Left = Math.Max(16, (host.Width - card.Width) / 2);
            card.Top = Math.Max(16, (host.Height - card.Height) / 2);
        };
        return host;
    }

    private static Label MakeChromeLabel(string text, ContentAlignment align, Color color, float size) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = align,
        ForeColor = color,
        Font = NightPitchTheme.FontBody(size),
        BackColor = NightPitchTheme.SurfacePanel
    };
}
