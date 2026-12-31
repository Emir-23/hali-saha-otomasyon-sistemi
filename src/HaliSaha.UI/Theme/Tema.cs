using System.Drawing.Drawing2D;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.UI.Controls;

namespace HaliSaha.UI.Theme;

/// <summary>
/// Uygulamanın görünümü: solda koyu menü, sağda açık zemin üzerinde beyaz kartlar. Renk, yazı ve düğme biçimleri yalnızca burada tanımlıdır.
/// </summary>
public static class Tema
{
    /// <summary>Koyu menünün renkleri.</summary>
    public static readonly Color MenuZemin = Color.FromArgb(0x1A, 0x21, 0x1E), MenuYazi = Color.FromArgb(0xF4, 0xF7, 0xF5),
        MenuSoluk = Color.FromArgb(0xA8, 0xB0, 0xAC), MenuSimge = Color.FromArgb(0x2F, 0xA8, 0x66),
        MenuSecili = Color.FromArgb(0x33, 0x40, 0x3A), MenuUzerinde = Color.FromArgb(0x26, 0x30, 0x2C), MenuCubuk = Color.FromArgb(0x18, 0x1E, 0x1B);

    public static readonly Color Surface = Color.FromArgb(0xF5, 0xF7, 0xF6);
    public static readonly Color SurfaceCard = Color.White;
    /// <summary>Kart içindeki alanlar: yazı kutusu, boş saat, seçim çubuğu.</summary>
    public static readonly Color SurfaceCardSubtle = Color.FromArgb(0xEF, 0xF3, 0xF1);
    public static readonly Color Vurgu = Color.FromArgb(0xE3, 0xEA, 0xE6);
    public static readonly Color OnSurface = Color.FromArgb(0x14, 0x20, 0x1A);
    public static readonly Color OnSurfaceMuted = Color.FromArgb(0x5C, 0x6B, 0x63);
    public static readonly Color OnCard = OnSurface;
    public static readonly Color OnCardMuted = OnSurfaceMuted;
    public static readonly Color Primary = Color.FromArgb(0x0E, 0x7A, 0x48);
    public static readonly Color PrimaryUstu = Color.FromArgb(0x0B, 0x67, 0x3C);
    /// <summary>Yeşil zemin üzerindeki ikinci derece yazı.</summary>
    public static readonly Color PrimarySoluk = Color.FromArgb(0xD5, 0xF0, 0xE1);
    public static readonly Color KapaliYazi = Color.FromArgb(0x8A, 0x98, 0x91);
    public static readonly Color Cizgi = Color.FromArgb(0xE6, 0xEC, 0xE9);

    /// <summary>Durum renkleri: açık zemin + koyu yazı (rozet ve uyarı satırları).</summary>
    public static readonly Color YesilZemin = Color.FromArgb(0xE1, 0xF3, 0xE9), YesilYazi = Color.FromArgb(0x0A, 0x62, 0x39);
    public static readonly Color SariZemin = Color.FromArgb(0xFF, 0xEF, 0xC9), SariYazi = Color.FromArgb(0x6B, 0x41, 0x00);
    public static readonly Color KirmiziZemin = Color.FromArgb(0xFD, 0xE6, 0xEA), KirmiziYazi = Color.FromArgb(0xA3, 0x1D, 0x38);
    public static readonly Color GriZemin = Color.FromArgb(0xEA, 0xEF, 0xEC), GriYazi = Color.FromArgb(0x46, 0x54, 0x4C);
    public static readonly Color MaviZemin = Color.FromArgb(0xDF, 0xEE, 0xF8), MaviYazi = Color.FromArgb(0x17, 0x54, 0x79);

    public static Font FontDisplay(float size = 26f) => YaziTipi.Al(Kalinlik.ExtraBold, size);
    public static Font FontHeadline(float size = 14f) => YaziTipi.Al(Kalinlik.ExtraBold, size);
    public static Font FontKalin(float size = 11f) => YaziTipi.Al(Kalinlik.Bold, size);
    public static Font FontLabel(float size = 10.5f) => YaziTipi.Al(Kalinlik.SemiBold, size);
    public static Font FontBody(float size = 10.5f) => YaziTipi.Al(Kalinlik.Medium, size);
    public static Font FontMenu(float size = 10.5f) => YaziTipi.Al(new FontFamily("Segoe UI Semibold"), size, FontStyle.Regular);

    /// <summary>Yazı verilen genişliğe sığmıyorsa aynı yazı tipinin küçüğünü döndürür.</summary>
    public static Font Sigan(string metin, Font yazi, int en, float enKucuk = 8.25f)
    {
        while (yazi.Size > enKucuk && TextRenderer.MeasureText(metin, yazi, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width > en)
            yazi = YaziTipi.Al(yazi.FontFamily, Math.Max(enKucuk, yazi.Size - 0.75f), yazi.Style);
        return yazi;
    }

    public static void ConfigureApplication(bool yogun = false)
    {
        WindowsFormsSettings.EnableFormSkins();
        WindowsFormsSettings.AllowRoundedWindowCorners = DefaultBoolean.True;
        WindowsFormsSettings.AllowHoverAnimation = DefaultBoolean.True;
        WindowsFormsSettings.AllowDefaultSvgImages = DefaultBoolean.True;
        WindowsFormsSettings.CompactUIMode = DefaultBoolean.True;
        WindowsFormsSettings.DefaultFont = FontBody();
        WindowsFormsSettings.DefaultMenuFont = FontBody();
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXICompact);
        WindowsFormsSettings.SetAccentColor(Primary); // Seçim ve onay kutuları mavi yerine tema yeşili
        YogunlukUygula(yogun);
    }

    /// <summary>Sayfaya açık görünüm verir; verilmezse sayfa, içinde açıldığı kabuğun koyu görünümünü alır.</summary>
    public static void AcikGorunum(UserLookAndFeel gorunum)
    {
        gorunum.UseDefaultLookAndFeel = false;
        gorunum.SetSkinStyle(SkinStyle.WXICompact);
    }

    /// <summary>
    /// Pencere çubuğuna menünün koyu rengini verir. Bir DevExpress görünümü bütün uygulamada tek renk paleti taşıdığı için
    /// sayfalardan ayrı bir görünüm (Office 2019 Black) kullanılır.
    /// </summary>
    public static void KoyuCerceve(UserLookAndFeel gorunum)
    {
        gorunum.UseDefaultLookAndFeel = false;
        gorunum.SetSkinStyle(SkinStyle.Office2019Black);
        var varsayilan = CommonSkins.GetSkin(gorunum).SvgPalettes[Skin.DefaultSkinPaletteName];
        if (varsayilan is null || varsayilan.CustomPalette is not null) return;
        var palet = new SvgPalette();
        foreach (var renk in varsayilan.Colors)
            palet.Colors.Add(new SvgColor(renk.Name, (renk.Value.ToArgb() & 0xFFFFFF) switch
            {
                0x262626 => MenuCubuk,
                0x323232 => MenuSecili,
                0x444444 => Color.FromArgb(0x3C, 0x4A, 0x43),
                _ => renk.Value
            }));
        varsayilan.CustomPalette = palet;
        LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
    }

    /// <summary>Tablo satır yüksekliği seçilen yoğunluğa göre değişir.</summary>
    public static bool Yogun { get; private set; }

    /// <summary>Yoğun: tablo satırları kısalır, ekrana daha çok kayıt sığar. Sonraki açılan ekranlarda geçerlidir.</summary>
    public static void YogunlukUygula(bool yogun) => Yogun = yogun;

    public static readonly Icon Logo = new(typeof(Tema).Assembly.GetManifestResourceStream("halisaha.ico")!);

    public static void FormuHazirla(XtraForm form)
    {
        form.IconOptions.Icon = Logo;
        form.Appearance.BackColor = Surface;
        form.Appearance.Options.UseBackColor = true;
        form.BackColor = Surface;
        form.ForeColor = OnSurface;
        form.Font = FontBody();
        form.AutoScaleMode = AutoScaleMode.None; // Boyutlar Olcu.Px ile ölçeklenir
    }

    /// <summary>Ekrandaki tek ana işlem.</summary>
    public static void StyleAccentButton(SimpleButton btn) => Boya(btn, Primary, Color.White, PrimaryUstu, 11f);

    /// <summary>İkinci derecede önemli işlem: yeşil yazılı, yumuşak zeminli.</summary>
    public static void StylePrimaryButton(SimpleButton btn) => Boya(btn, YesilZemin, YesilYazi, Color.FromArgb(0xCD, 0xEA, 0xDA));

    public static void StyleGhostButton(SimpleButton btn) => Boya(btn, GriZemin, Color.FromArgb(0x22, 0x32, 0x2A), Color.FromArgb(0xDC, 0xE4, 0xE0));

    public static void StyleDangerButton(SimpleButton btn) => Boya(btn, KirmiziZemin, KirmiziYazi, Color.FromArgb(0xFA, 0xD2, 0xDA));

    /// <summary>Yeşil kartın üzerindeki beyaz düğme.</summary>
    public static void StyleBeyazButton(SimpleButton btn) => Boya(btn, Color.White, YesilYazi, PrimarySoluk);

    /// <summary>Yeşil kartın üzerindeki ikinci derece düğme.</summary>
    public static void StyleYesilUstuButton(SimpleButton btn) => Boya(btn, Color.FromArgb(0x2B, 0x8D, 0x5F), Color.White, Color.FromArgb(0x3A, 0x9A, 0x6D));

    /// <summary>Şu an basılamayan düğme.</summary>
    public static void StyleDisabledButton(SimpleButton btn) => Boya(btn, SurfaceCardSubtle, KapaliYazi, SurfaceCardSubtle, btn.Appearance.Font.Size);

    /// <summary>Seçim çubuğundaki bir seçenek.</summary>
    /// <param name="yol">Seçeneklerin üzerinde durduğu çubuğun rengi.</param>
    public static void StyleSecenek(YuvarlakDugme btn, bool secili, bool ayrik, Color yol)
    {
        if (secili && ayrik) StyleAccentButton(btn);
        else if (secili) Boya(btn, Color.White, YesilYazi, Color.White);
        else if (ayrik) StyleGhostButton(btn);
        else Boya(btn, yol, OnSurfaceMuted, Karistir(yol, Color.White, 0.5f));
        btn.Kenar = secili && !ayrik ? Color.FromArgb(0xD3, 0xDD, 0xD8) : Color.Empty;
        btn.Invalidate();
    }

    /// <summary>İki rengi karıştırır; oran 0 ise ilki, 1 ise ikincisi.</summary>
    public static Color Karistir(Color a, Color b, float oran) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * oran), (int)(a.G + (b.G - a.G) * oran), (int)(a.B + (b.B - a.B) * oran));

    /// <summary>Kartların ortak zemini: yuvarlak köşe ve altında yumuşak gölge. Gölge kartın kendi sınırı içinde kalır.</summary>
    public static GraphicsPath KartZemini(Graphics g, Size boy, Color sayfa, Color kart)
    {
        g.Clear(sayfa);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = KartAlani(boy);
        for (var i = KartPayi; i > 0; i--)
        {
            using var golge = Simge.Yuvarlak(Rectangle.Inflate(r, i, i) with { Y = r.Y - i + 2.Px() }, KartKosesi + i);
            using var iz = new SolidBrush(Color.FromArgb(i > KartPayi / 2 ? 2 : 3, 0x14, 0x28, 0x1E));
            g.FillPath(iz, golge);
        }
        var yol = Simge.Yuvarlak(r, KartKosesi);
        using var firca = new SolidBrush(kart);
        g.FillPath(firca, yol);
        return yol;
    }

    public static int KartKosesi => 20.Px();
    public static int KartPayi => 6.Px();
    public static Rectangle KartAlani(Size boy) => new(KartPayi, KartPayi - 2.Px(), boy.Width - 2 * KartPayi - 1, boy.Height - 2 * KartPayi - 1);

    private static void Boya(SimpleButton btn, Color zemin, Color yazi, Color uzerinde, float punto = 10.5f)
    {
        btn.ButtonStyle = BorderStyles.Default;
        btn.Cursor = Cursors.Hand;
        foreach (var (gorunum, renk) in new[] { (btn.Appearance, zemin), (btn.AppearanceHovered, uzerinde), (btn.AppearancePressed, zemin), (btn.AppearanceDisabled, zemin) })
        {
            gorunum.BackColor = renk;
            gorunum.ForeColor = yazi;
            gorunum.Font = FontKalin(punto);
            gorunum.Options.UseBackColor = true;
            gorunum.Options.UseForeColor = true;
            gorunum.Options.UseFont = true;
        }
    }

    public static void StyleCardGrid(GridView view)
    {
        view.OptionsView.EnableAppearanceOddRow = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsMenu.EnableColumnMenu = false;
        view.OptionsBehavior.Editable = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.None;
        view.RowHeight = Yogun ? 40.Px() : 58.Px();
        view.ColumnPanelRowHeight = 38.Px();
        view.BorderStyle = BorderStyles.NoBorder;
        view.Appearance.Row.Font = FontBody(10.5f);
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.HorzLine.BackColor = Cizgi;
        view.Appearance.HorzLine.Options.UseBackColor = true;
        foreach (var (gorunum, zemin) in new[]
                 {
                     (view.Appearance.Empty, SurfaceCard), (view.Appearance.Row, SurfaceCard), (view.Appearance.HeaderPanel, SurfaceCard),
                     (view.Appearance.FocusedRow, YesilZemin), (view.Appearance.HideSelectionRow, YesilZemin)
                 })
        {
            gorunum.BackColor = zemin;
            gorunum.ForeColor = OnCard;
            gorunum.Options.UseBackColor = true;
            gorunum.Options.UseForeColor = true;
        }
    }
}
