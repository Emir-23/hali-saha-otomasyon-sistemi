using System.Drawing.Drawing2D;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Yüzdeleri çubukla gösteren liste: sahaların doluluğu, ödemenin halı sahalara dağılımı.</summary>
public class DolulukListesi : Control
{
    private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
    private readonly bool _aciklamaSagda;
    private List<(string Ad, double Yuzde, string Aciklama)> _satirlar = [];

    /// <param name="aciklamaSagda">true: sağda kalın yazılan yüzde değil açıklamadır (ör. tutar). Dar yerde ortadaki soluk yazı düşer.</param>
    public DolulukListesi(bool aciklamaSagda = false)
    {
        _aciklamaSagda = aciklamaSagda;
        Dock = DockStyle.Fill;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    public int IcerikBoyu => Math.Max(1, _satirlar.Count) * 70.Px();

    public void Goster(IEnumerable<(string Ad, double Yuzde, string Aciklama)> satirlar)
    {
        _satirlar = satirlar.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.SurfaceCard);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var (kalin, ince) = (Tema.FontKalin(11f), Tema.FontBody(10.5f));
        for (var i = 0; i < _satirlar.Count; i++)
        {
            var (ad, yuzde, aciklama) = _satirlar[i];
            var ust = i * 70.Px() + 4.Px();
            var (sag, orta) = _aciklamaSagda ? (aciklama, $"%{yuzde:0.#}") : ($"%{yuzde:0.#}", aciklama);
            var adEn = TextRenderer.MeasureText(ad, kalin).Width + 6.Px();
            var kalan = Width - TextRenderer.MeasureText(sag, kalin).Width - 6.Px();
            TextRenderer.DrawText(g, ad, kalin, new Rectangle(0, ust, kalan, 24.Px()), Tema.OnCard, Bicim);
            if (adEn + TextRenderer.MeasureText(orta, ince).Width <= kalan)
                TextRenderer.DrawText(g, orta, ince, new Rectangle(adEn, ust + 1.Px(), kalan - adEn, 24.Px()), Tema.OnCardMuted, Bicim);
            TextRenderer.DrawText(g, sag, kalin, new Rectangle(0, ust, Width, 24.Px()), Tema.YesilYazi, Bicim | TextFormatFlags.Right);
            var yol = new Rectangle(0, ust + 32.Px(), Width - 1, 12.Px());
            Doldur(g, yol, Tema.SurfaceCardSubtle);
            if (yuzde > 0) Doldur(g, yol with { Width = Math.Max(yol.Height, (int)(yol.Width * Math.Min(100, yuzde) / 100)) }, Tema.Primary);
        }
    }

    private static void Doldur(Graphics g, Rectangle r, Color renk)
    {
        using var yol = Simge.Yuvarlak(r, r.Height / 2);
        using var firca = new SolidBrush(renk);
        g.FillPath(firca, yol);
    }
}
