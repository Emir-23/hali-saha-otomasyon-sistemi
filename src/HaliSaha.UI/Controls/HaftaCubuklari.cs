using System.Drawing.Drawing2D;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Son günlerin tutarını yuvarlak çubuklarla gösterir; bugünün çubuğu koyudur. Dar yerde tutarlar yalnızca üzerine gelince yazılır.</summary>
public class HaftaCubuklari : Control
{
    private List<(string Ad, decimal Tutar)> _gunler = [];
    private int _uzerinde = -1;

    public HaftaCubuklari()
    {
        Dock = DockStyle.Fill;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    public void Goster(IEnumerable<(string Ad, decimal Tutar)> gunler)
    {
        _gunler = gunler.ToList();
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var yeni = _gunler.Count == 0 ? -1 : Math.Clamp(e.X * _gunler.Count / Math.Max(1, Width), 0, _gunler.Count - 1);
        if (yeni == _uzerinde) return;
        _uzerinde = yeni;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = -1;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.SurfaceCard);
        if (_gunler.Count == 0) return;
        if (_gunler.All(x => x.Tutar == 0))
        {
            BosDurum.Ciz(g, ClientRectangle, Simge.Grafik, "Son 7 günde ödeme alınmadı.", Tema.FontBody());
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        const TextFormatFlags bicim = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        var pay = Width / (float)_gunler.Count;
        var en = (int)Math.Min(44.Px(), pay - 10.Px());
        var sigiyor = _gunler.Max(x => TextRenderer.MeasureText(Metin.Para(x.Tutar), Tema.FontLabel(9.5f)).Width) <= pay;
        var (ust, alt) = (26.Px(), Height - 30.Px());
        var enCok = _gunler.Max(x => x.Tutar);
        for (var i = 0; i < _gunler.Count; i++)
        {
            var (ad, tutar) = _gunler[i];
            var bolme = new Rectangle((int)(i * pay), 0, (int)pay, Height);
            var boy = Math.Max(4.Px(), (int)((alt - ust) * (double)(Math.Max(0, tutar) / enCok)));
            var bugun = i == _gunler.Count - 1;
            using (var yol = Simge.Yuvarlak(new Rectangle(bolme.X + (bolme.Width - en) / 2, alt - boy, en, boy), Math.Min(9.Px(), boy / 2)))
            using (var firca = new SolidBrush(bugun ? Tema.Primary : tutar <= 0 ? Tema.SurfaceCardSubtle : i == _uzerinde ? Color.FromArgb(0x7F, 0xBF, 0x9E) : Color.FromArgb(0xB4, 0xDB, 0xC7)))
                g.FillPath(firca, yol);
            TextRenderer.DrawText(g, ad, Tema.FontLabel(9.5f), bolme with { Y = alt + 6.Px(), Height = 24.Px() }, bugun ? Tema.OnCard : Tema.OnCardMuted, bicim);
            if (i != _uzerinde && (!sigiyor || tutar <= 0)) continue;
            var yazi = Metin.Para(tutar);
            var yaziEn = TextRenderer.MeasureText(yazi, Tema.FontKalin(9.5f)).Width + 8;
            TextRenderer.DrawText(g, yazi, Tema.FontKalin(9.5f),
                new Rectangle(Math.Clamp(bolme.X + (bolme.Width - yaziEn) / 2, 0, Math.Max(0, Width - yaziEn)), alt - boy - 25.Px(), yaziEn, 22.Px()), Tema.OnCard, bicim);
        }
    }
}
