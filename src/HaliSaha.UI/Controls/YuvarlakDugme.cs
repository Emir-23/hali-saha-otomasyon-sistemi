using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>
/// Yumuşak köşeli düğme. Tıklama, klavye ve odak davranışı DevExpress SimpleButton'dan gelir, yalnızca çizimi farklıdır.
/// İki satırlı yazıda ("Saha 1\n1.600 ₺") ikinci satır soluk görünür.
/// </summary>
public class YuvarlakDugme : SimpleButton
{
    private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
    private bool _uzerinde, _basili;

    public YuvarlakDugme() => SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

    /// <summary>Kenar çizgisi; boşsa çizilmez.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color Kenar { get; set; }

    /// <summary>Köşeler tam yuvarlanır: kare düğme daire, uzun düğme hap biçimini alır.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool TamYuvarlak { get; set; }

    protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _uzerinde = _basili = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _basili = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _basili = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var gorunum = _uzerinde && !_basili && Enabled ? AppearanceHovered : Appearance;
        using (var yol = Simge.Yuvarlak(new Rectangle(0, 0, Width - 1, Height - 1), TamYuvarlak ? Height / 2 : Math.Min(13.Px(), Height / 2)))
        {
            using (var firca = new SolidBrush(gorunum.BackColor)) g.FillPath(firca, yol);
            var odakta = Focused && ShowFocusCues;
            if (odakta || Kenar != Color.Empty)
            {
                using var kalem = new Pen(odakta ? Tema.OnSurface : Kenar, odakta ? 2.Px() : 1);
                g.DrawPath(kalem, yol);
            }
        }

        var yazi = Appearance.Font;
        var satirlar = Text.Split('\n');
        var resim = ImageOptions.Image;
        if (satirlar.Length > 1)
        {
            var ince = Tema.Sigan(satirlar[1], Tema.FontBody(9.5f), Width - 10, 7.5f);
            var (b1, b2) = (yazi.Height, ince.Height);
            var ust = (Height - b1 - b2 - 2.Px()) / 2;
            TextRenderer.DrawText(g, satirlar[0], yazi, new Rectangle(4, ust, Width - 8, b1), gorunum.ForeColor, Bicim | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, satirlar[1], ince, new Rectangle(4, ust + b1 + 2.Px(), Width - 8, b2),
                Enabled ? Tema.Karistir(gorunum.ForeColor, gorunum.BackColor, 0.25f) : gorunum.ForeColor, Bicim | TextFormatFlags.HorizontalCenter);
            return;
        }

        var yaziEn = Text == "" ? 0 : TextRenderer.MeasureText(g, Text, yazi, Size, Bicim | TextFormatFlags.NoPadding).Width;
        var bosluk = resim is null || yaziEn == 0 ? 0 : 8.Px();
        var toplam = Math.Min(Width - 12.Px(), yaziEn + bosluk + (resim?.Width ?? 0));
        var x = (Width - toplam) / 2;
        if (resim is not null)
        {
            g.DrawImage(resim, x, (Height - resim.Height) / 2, resim.Width, resim.Height);
            x += resim.Width + bosluk;
        }
        if (yaziEn > 0)
            TextRenderer.DrawText(g, Text, yazi, new Rectangle(x, 0, Width - x - 4, Height), gorunum.ForeColor, Bicim | TextFormatFlags.NoPadding);
    }
}
