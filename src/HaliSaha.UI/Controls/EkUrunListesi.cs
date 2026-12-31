using System.Drawing.Drawing2D;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Rezervasyona eklenebilecek ürünler; satıra tıklayınca seçilir veya bırakılır.</summary>
public class EkUrunListesi : KaydirmaliPanel
{
    private readonly HashSet<int> _secili = [];
    private List<Urun> _urunler = [];

    public event Action? Degisti;

    public int IcerikBoyu => _urunler.Count * 46.Px();
    public List<Urun> Secili => _urunler.Where(x => _secili.Contains(x.Id)).ToList();

    public void Goster(IEnumerable<Urun> urunler)
    {
        _urunler = urunler.ToList();
        foreach (var eski in Controls.Cast<Control>().ToList()) eski.Dispose();
        foreach (var u in _urunler)
        {
            var satir = new Satir(u, () => _secili.Contains(u.Id)) { Dock = DockStyle.Top, Height = 46.Px() };
            satir.Click += (_, _) => Degistir(u.Id);
            Controls.Add(satir);
            satir.BringToFront();
        }
    }

    public void Degistir(int urunId)
    {
        if (!_secili.Remove(urunId)) _secili.Add(urunId);
        foreach (Control satir in Controls) satir.Invalidate();
        Degisti?.Invoke();
    }

    private sealed class Satir : Control
    {
        private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter;
        private readonly Urun _urun;
        private readonly Func<bool> _secili;
        private bool _uzerinde;

        public Satir(Urun urun, Func<bool> secili)
        {
            (_urun, _secili) = (urun, secili);
            Text = urun.Ad;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false); // Hızlı iki tıklama iki ayrı tıklama sayılsın
            MouseEnter += (_, _) => { _uzerinde = true; Invalidate(); };
            MouseLeave += (_, _) => { _uzerinde = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var secili = _secili();
            g.Clear(Parent!.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if (secili || _uzerinde)
            {
                using var yol = Simge.Yuvarlak(new Rectangle(0, 2.Px(), Width - 1, Height - 5.Px()), 12.Px());
                using var firca = new SolidBrush(secili ? Tema.YesilZemin : Tema.SurfaceCardSubtle);
                g.FillPath(firca, yol);
            }

            var kutu = new Rectangle(10.Px(), (Height - 20.Px()) / 2, 20.Px(), 20.Px());
            using (var yol = Simge.Yuvarlak(kutu, 6.Px()))
            {
                using var firca = new SolidBrush(secili ? Tema.Primary : Color.White);
                using var kalem = new Pen(secili ? Tema.Primary : Color.FromArgb(0xB4, 0xC1, 0xBA));
                g.FillPath(firca, yol);
                g.DrawPath(kalem, yol);
            }
            if (secili) Simge.Ciz(g, Simge.Onay, Rectangle.Inflate(kutu, -4.Px(), -4.Px()), Color.White);

            var alan = new Rectangle(42.Px(), 0, Width - 54.Px(), Height);
            TextRenderer.DrawText(g, _urun.Ad, Tema.FontLabel(10.5f), alan, Tema.OnCard, Bicim);
            TextRenderer.DrawText(g, Metin.Para(_urun.BirimFiyat), Tema.FontBody(10.5f), alan, secili ? Tema.YesilYazi : Tema.OnCardMuted, Bicim | TextFormatFlags.Right);
        }
    }
}
