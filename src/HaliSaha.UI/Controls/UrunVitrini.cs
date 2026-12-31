using DevExpress.XtraEditors;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Ürünleri arama ve kategoriyle süzülen kartlar halinde gösterir. Satış ve sipariş ekranları ortak kullanır.</summary>
public class UrunVitrini : Panel, IBoyuUyan
{
    private readonly KartDizisi _kartlar = new(230, 440, 226, 12);
    private readonly SecimCubugu<string> _kategori = new([("Tümü", ""), ("İçecek", "İçecek"), ("Kiralama", "Kiralama"), ("Ekipman", "Ekipman")]);
    private readonly TextEdit _arama = new();
    private readonly Panel _ust;
    private List<Urun> _urunler = [];

    public event Action<Urun>? Secildi;

    /// <summary>Süzülmemiş listenin boyu: kategori değiştikçe yandaki sepet oynamaz.</summary>
    public int DogalBoy => _ust.Height + _kartlar.BoyHesapla(_urunler.Count);

    public event Action? DogalBoyDegisti;

    /// <summary>Ürün kartları uzamaz; sepete ekledikçe tıklanan yer kaymasın.</summary>
    public void Uzat(int boy) { }

    public UrunVitrini()
    {
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        _arama.Properties.NullValuePrompt = "Ürün ara";
        var arama = UiChrome.Kutu(_arama, 230);
        arama.Dock = DockStyle.Right;
        _kategori.Dock = DockStyle.Left;

        var ust = _ust = new Panel { Dock = DockStyle.Top, Height = 58.Px(), Padding = new Padding(6.Px(), 0, 6.Px(), 12.Px()) };
        ust.SizeChanged += (_, _) => arama.Width = Math.Clamp(ust.Width - ust.Padding.Horizontal - _kategori.Width - 12.Px(), 110.Px(), 230.Px());
        ust.Controls.Add(arama);
        ust.Controls.Add(_kategori);
        Controls.Add(_kartlar);
        Controls.Add(ust);

        _kategori.Secildi += _ => Ciz();
        _arama.EditValueChanged += (_, _) => Ciz();
    }

    public void Goster(List<Urun> urunler)
    {
        _urunler = urunler;
        Ciz();
        DogalBoyDegisti?.Invoke();
    }

    private void Ciz()
    {
        var aranan = _arama.Text.Trim();
        _kartlar.Goster(_urunler
            .Where(u => (_kategori.Secili == "" || u.Kategori == _kategori.Secili) && u.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
            .Select(u =>
            {
                var kart = new UrunKarti(u);
                kart.Click += (_, _) => Secildi?.Invoke(u);
                return kart;
            }));
    }

    private sealed class UrunKarti : Control
    {
        private readonly Urun _urun;
        private bool _uzerinde;

        public UrunKarti(Urun urun)
        {
            _urun = urun;
            Text = urun.Ad;
            Enabled = urun.StokAdedi > 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var kart = Tema.KartZemini(g, Size, Tema.Surface, Tema.SurfaceCard))
                if (_uzerinde && Enabled)
                {
                    using var kalem = new Pen(Color.FromArgb(0x9F, 0xCF, 0xB6), 2.Px());
                    g.DrawPath(kalem, kart);
                }
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            const TextFormatFlags bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter;
            var ic = Rectangle.Inflate(ClientRectangle, -20.Px(), -18.Px());
            var resim = new Rectangle(ic.X, ic.Y, ic.Width, 100.Px());
            var (zemin, renk) = Enabled ? Simge.KategoriRengi(_urun.Kategori) : (Tema.GriZemin, Tema.KapaliYazi);
            using (var yol = Simge.Yuvarlak(resim, 14.Px()))
            using (var firca = new SolidBrush(zemin))
                g.FillPath(firca, yol);
            var simge = 40.Px();
            Simge.Ciz(g, Simge.Kategori(_urun.Kategori), new Rectangle(resim.X + (resim.Width - simge) / 2, resim.Y + (resim.Height - simge) / 2, simge, simge), renk);

            var (sol, en) = (ic.X + 4.Px(), ic.Width - 8.Px());
            TextRenderer.DrawText(g, _urun.Ad, Tema.FontKalin(12f), new Rectangle(sol, resim.Bottom + 10.Px(), en, 28.Px()),
                Enabled ? Tema.OnCard : Tema.OnCardMuted, bicim);
            TextRenderer.DrawText(g, Metin.Para(_urun.BirimFiyat), Tema.FontHeadline(14f), new Rectangle(sol, ic.Bottom - 32.Px(), en, 30.Px()),
                Enabled ? Tema.YesilYazi : Tema.OnCardMuted, bicim);
            var stok = _urun.StokAdedi == 0 ? "Tükendi" : $"{_urun.StokAdedi} adet var";
            TextRenderer.DrawText(g, stok, Tema.FontBody(10f), new Rectangle(sol, ic.Bottom - 32.Px(), en, 30.Px()),
                _urun.StokAdedi <= _urun.KritikStok ? Tema.SariYazi : Tema.OnCardMuted, bicim | TextFormatFlags.Right);
        }
    }
}
