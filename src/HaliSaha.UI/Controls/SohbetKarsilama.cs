using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.XtraEditors;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Karşılama ekranındaki örnek soru.</summary>
public sealed record OrnekSoru(string Soru, string Aciklama, string Simge);

/// <summary>Henüz soru sorulmamış sohbet: ortada karşılama yazısı ve tıklanınca sorulan örnek soru kartları.</summary>
public class SohbetKarsilama : Panel
{
    private readonly string _baslik, _aciklama;
    private readonly SimpleButton[] _kartlar;

    public SohbetKarsilama(string baslik, string aciklama, IEnumerable<OrnekSoru> sorular, Action<string> sor)
    {
        (_baslik, _aciklama) = (baslik, aciklama);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        BackColor = Tema.Surface;
        _kartlar = sorular.Select(s => new SoruKarti(s, () => sor(s.Soru))).ToArray<SimpleButton>();
        Controls.AddRange(_kartlar);
    }

    private static int KartBoyu => 82.Px();
    private static int Ara => 14.Px();
    private static int Isaret => 60.Px();
    private int SutunEni => Math.Min(780.Px(), Width - 8.Px());
    private int AciklamaBoyu => TextRenderer.MeasureText(_aciklama, Tema.FontBody(11.5f), new Size(SutunEni, int.MaxValue), Bicim).Height;
    private int Ust => Math.Max(0, (Height - (Isaret + 18.Px() + 42.Px() + 6.Px() + AciklamaBoyu + 28.Px() + 2 * KartBoyu + Ara)) / 2);
    private const TextFormatFlags Bicim = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var (sol, en) = ((Width - SutunEni) / 2, (SutunEni - Ara) / 2);
        var y = Ust + Isaret + 18.Px() + 42.Px() + 6.Px() + AciklamaBoyu + 28.Px();
        for (var i = 0; i < _kartlar.Length; i++)
            _kartlar[i].Bounds = new Rectangle(sol + i % 2 * (en + Ara), y + i / 2 * (KartBoyu + Ara), en, KartBoyu);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var daire = new Rectangle((Width - Isaret) / 2, Ust, Isaret, Isaret);
        using (var yesil = new SolidBrush(Tema.Primary)) g.FillEllipse(yesil, daire);
        Simge.Ciz(g, Simge.Fikir, Rectangle.Inflate(daire, -16.Px(), -16.Px()), Color.White);
        var y = daire.Bottom + 18.Px();
        TextRenderer.DrawText(g, _baslik, Tema.Sigan(_baslik, Tema.FontHeadline(21f), SutunEni), new Rectangle((Width - SutunEni) / 2, y, SutunEni, 42.Px()), Tema.OnSurface,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, _aciklama, Tema.FontBody(11.5f), new Rectangle((Width - SutunEni) / 2, y + 48.Px(), SutunEni, AciklamaBoyu + 2), Tema.OnSurfaceMuted, Bicim);
    }

    private sealed class SoruKarti : SimpleButton
    {
        private readonly OrnekSoru _soru;
        private bool _uzerinde;

        public SoruKarti(OrnekSoru soru, Action tikla)
        {
            _soru = soru;
            Text = soru.Soru;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Click += (_, _) => tikla();
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Tema.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var odakta = Focused && ShowFocusCues;
            using (var yol = Simge.Yuvarlak(new Rectangle(1, 1, Width - 3, Height - 3), 18.Px()))
            {
                using var firca = new SolidBrush(Tema.SurfaceCard);
                g.FillPath(firca, yol);
                using var kalem = new Pen(_uzerinde || odakta ? Tema.Primary : Tema.Cizgi, _uzerinde || odakta ? 1.5f.Px() : 1f);
                g.DrawPath(kalem, yol);
            }
            var kutu = new Rectangle(18.Px(), (Height - 44.Px()) / 2, 44.Px(), 44.Px());
            Simge.Kutucuk(g, _soru.Simge, kutu, Tema.YesilZemin, Tema.YesilYazi);
            const TextFormatFlags bicim = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
            var (sol, en) = (kutu.Right + 14.Px(), Width - kutu.Right - 28.Px());
            var (kalin, ince) = (Tema.Sigan(_soru.Soru, Tema.FontKalin(11f), en, 9.5f), Tema.Sigan(_soru.Aciklama, Tema.FontBody(9.75f), en, 8.5f));
            var (boy1, boy2) = (kalin.Height + 4.Px(), ince.Height + 4.Px()); // Yazı tipinin alt uzantıları (g, ş, y) kesilmesin
            var ust = (Height - boy1 - boy2) / 2;
            TextRenderer.DrawText(g, _soru.Soru, kalin, new Rectangle(sol, ust, en, boy1), Tema.OnCard, bicim);
            TextRenderer.DrawText(g, _soru.Aciklama, ince, new Rectangle(sol, ust + boy1, en, boy2), Tema.OnCardMuted, bicim);
        }
    }
}
