using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace HaliSaha.UI.Theme;

/// <summary>
/// Night Pitch marka renkleri + DevExpress WXI (Windows 11) görünümü.
/// </summary>
public static class NightPitchTheme
{
    public static readonly Color Surface = Color.FromArgb(0x12, 0x16, 0x14);
    public static readonly Color SurfacePanel = Color.FromArgb(0x1A, 0x21, 0x1E);
    public static readonly Color SurfacePanelElevated = Color.FromArgb(0x24, 0x2C, 0x28);
    public static readonly Color SurfaceCard = Color.FromArgb(0x1C, 0x24, 0x21);
    public static readonly Color SurfaceCardSubtle = Color.FromArgb(0x25, 0x2F, 0x2B);
    public static readonly Color OnSurface = Color.FromArgb(0xF4, 0xF7, 0xF5);
    public static readonly Color OnSurfaceMuted = Color.FromArgb(0xA8, 0xB0, 0xAC);
    public static readonly Color OnCard = Color.FromArgb(0xF4, 0xF7, 0xF5);
    public static readonly Color OnCardMuted = Color.FromArgb(0xA8, 0xB0, 0xAC);
    public static readonly Color Primary = Color.FromArgb(0x1F, 0x8A, 0x4C);
    public static readonly Color Accent = Color.FromArgb(0xC8, 0xF5, 0x31);
    public static readonly Color AccentHover = Color.FromArgb(0xDB, 0xFF, 0x6D);
    public static readonly Color OnAccent = Color.FromArgb(0x16, 0x1E, 0x00);
    public static readonly Color Danger = Color.FromArgb(0xE1, 0x1D, 0x48);
    public static readonly Color Warning = Color.FromArgb(0xF5, 0x9E, 0x0B);
    public static readonly Color Success = Color.FromArgb(0x16, 0xA3, 0x4A);
    public static readonly Color OutlineDark = Color.FromArgb(0x2C, 0x34, 0x30);
    public static readonly Color OutlineLight = Color.FromArgb(0x2C, 0x34, 0x30);
    public static readonly Color PrimaryContainer = Color.FromArgb(0xC3, 0xFF, 0xCE);
    public static readonly Color WarningContainer = Color.FromArgb(0xFF, 0xEE, 0xDE);
    public static readonly Color DangerContainer = Color.FromArgb(0xFF, 0xED, 0xEC);
    public static readonly Color SuccessContainer = Color.FromArgb(0xC5, 0xFF, 0xC8);

    public static Font FontDisplay(float size = 22f) => new("Segoe UI Semibold", size, FontStyle.Bold);
    public static Font FontHeadline(float size = 14f) => new("Segoe UI Semibold", size, FontStyle.Bold);
    public static Font FontBody(float size = 10f) => new("Segoe UI", size, FontStyle.Regular);
    public static Font FontLabel(float size = 9.5f) => new("Segoe UI Semibold", size, FontStyle.Regular);

    public static void ConfigureApplication()
    {
        WindowsFormsSettings.ForceDirectXPaint();
        WindowsFormsSettings.EnableFormSkins();
        WindowsFormsSettings.AllowRoundedWindowCorners = DefaultBoolean.True;
        WindowsFormsSettings.AllowHoverAnimation = DefaultBoolean.True;
        WindowsFormsSettings.AllowDefaultSvgImages = DefaultBoolean.True;
        WindowsFormsSettings.CompactUIMode = DefaultBoolean.True;
        WindowsFormsSettings.DefaultFont = FontBody(10f);
        WindowsFormsSettings.DefaultMenuFont = FontBody(10f);
        UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXICompact.Darkness);
    }

    public static void ApplyDarkForm(XtraForm form)
    {
        form.LookAndFeel.UseDefaultLookAndFeel = true;
        form.Appearance.BackColor = Surface;
        form.Appearance.Options.UseBackColor = true;
        form.BackColor = Surface;
        form.ForeColor = OnSurface;
        form.Font = FontBody(10f);
        form.AutoScaleMode = AutoScaleMode.Dpi;
    }

    public static void StyleInput(TextEdit edit)
    {
        edit.Properties.UseAdvancedMode = DefaultBoolean.True;
        edit.Properties.Appearance.Font = FontBody(11f);
        edit.Properties.Appearance.Options.UseFont = true;
        edit.MinimumSize = new Size(0, 40);
        edit.Height = 40;
    }

    public static LabelControl MakeLabel(string text, Font font, Color color, bool wrap = false)
    {
        var lbl = new LabelControl
        {
            Text = text,
            AutoSizeMode = wrap ? LabelAutoSizeMode.Vertical : LabelAutoSizeMode.Horizontal
        };
        lbl.Appearance.Font = font;
        lbl.Appearance.ForeColor = color;
        lbl.Appearance.Options.UseFont = true;
        lbl.Appearance.Options.UseForeColor = true;
        if (wrap) lbl.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        return lbl;
    }

    public static void StyleAccentButton(SimpleButton btn)
    {
        btn.LookAndFeel.UseDefaultLookAndFeel = true;
        btn.Appearance.BackColor = Accent;
        btn.Appearance.ForeColor = OnAccent;
        btn.Appearance.Font = FontLabel(10.5f);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.AppearanceHovered.BackColor = AccentHover;
        btn.AppearanceHovered.ForeColor = OnAccent;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.AppearanceHovered.Options.UseForeColor = true;
        btn.ButtonStyle = BorderStyles.Default;
        btn.MinimumSize = new Size(120, 44);
        btn.Cursor = Cursors.Hand;
    }

    public static void StylePrimaryButton(SimpleButton btn)
    {
        btn.LookAndFeel.UseDefaultLookAndFeel = true;
        btn.Appearance.BackColor = Primary;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = FontLabel(10f);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.ButtonStyle = BorderStyles.Default;
        btn.MinimumSize = new Size(100, 40);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleGhostButton(SimpleButton btn)
    {
        btn.LookAndFeel.UseDefaultLookAndFeel = true;
        btn.Appearance.Options.UseBackColor = false;
        btn.Appearance.ForeColor = OnSurface;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseBorderColor = false;
        btn.Appearance.Font = FontLabel(10f);
        btn.Appearance.Options.UseFont = true;
        btn.ButtonStyle = BorderStyles.Default;
        btn.MinimumSize = new Size(100, 40);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleDangerButton(SimpleButton btn)
    {
        btn.LookAndFeel.UseDefaultLookAndFeel = true;
        btn.Appearance.BackColor = Danger;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.ButtonStyle = BorderStyles.Default;
        btn.MinimumSize = new Size(100, 40);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleCardGrid(GridControl grid, GridView view)
    {
        grid.LookAndFeel.UseDefaultLookAndFeel = true;
        view.Appearance.Empty.BackColor = SurfaceCard;
        view.Appearance.Row.BackColor = SurfaceCard;
        view.Appearance.Row.ForeColor = OnCard;
        view.Appearance.Row.Font = FontBody(10f);
        view.Appearance.OddRow.BackColor = SurfaceCardSubtle;
        view.Appearance.OddRow.ForeColor = OnCard;
        view.Appearance.HeaderPanel.BackColor = SurfaceCardSubtle;
        view.Appearance.HeaderPanel.ForeColor = OnCardMuted;
        view.Appearance.HeaderPanel.Font = FontLabel(9f);
        view.Appearance.FocusedRow.BackColor = Color.FromArgb(0x1F, 0x4A, 0x32);
        view.Appearance.FocusedRow.ForeColor = OnCard;
        view.Appearance.HideSelectionRow.BackColor = Color.FromArgb(0x1A, 0x3A, 0x28);
        view.Appearance.HideSelectionRow.ForeColor = OnCard;
        view.OptionsView.EnableAppearanceOddRow = true;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.FindNullPrompt = "Tabloda ara...";
        view.OptionsBehavior.Editable = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.RowFocus;
        view.RowHeight = 34;
        view.BorderStyle = BorderStyles.NoBorder;
        view.Appearance.Empty.Options.UseBackColor = true;
        view.Appearance.Row.Options.UseBackColor = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.OddRow.Options.UseBackColor = true;
        view.Appearance.OddRow.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;
        view.Appearance.HideSelectionRow.Options.UseBackColor = true;
        view.Appearance.HideSelectionRow.Options.UseForeColor = true;
    }

    public static PanelControl CreateCardPanel()
    {
        var p = new PanelControl
        {
            BorderStyle = BorderStyles.Default,
            Padding = new Padding(8)
        };
        p.LookAndFeel.UseDefaultLookAndFeel = true;
        p.Appearance.BackColor = SurfaceCard;
        p.Appearance.ForeColor = OnCard;
        p.Appearance.Options.UseBackColor = true;
        p.Appearance.Options.UseForeColor = true;
        return p;
    }

    public static LabelControl CreateMutedLabel(string text)
    {
        var lbl = new LabelControl { Text = text, AutoSizeMode = LabelAutoSizeMode.Horizontal };
        lbl.Appearance.ForeColor = OnSurfaceMuted;
        lbl.Appearance.Font = FontBody(9.5f);
        lbl.Appearance.Options.UseForeColor = true;
        lbl.Appearance.Options.UseFont = true;
        return lbl;
    }
}
