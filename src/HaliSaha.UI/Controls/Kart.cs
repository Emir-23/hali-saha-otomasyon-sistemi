using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Yuvarlak köşeli, isteğe bağlı başlıklı kart. Ekranlardaki bütün bölümler bununla kurulur.</summary>
public class Kart : Panel
{
    private readonly Panel? _ust;
    private readonly Etiket? _baslik;
    private EsnekBosluk? _esnek;

    /// <param name="sagda">Başlığın sağında görünecek düğme veya arama kutusu.</param>
    public Kart(string? baslik = null, params Control[] sagda)
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        Padding = new Padding(28.Px(), 22.Px(), 28.Px(), 28.Px());
        BackColor = Tema.SurfaceCard;
        if (baslik is null) return;

        _ust = new Panel { Dock = DockStyle.Top, Height = 60.Px(), Padding = new Padding(0, 0, 0, 14.Px()) };
        _baslik = new Etiket
        {
            Text = baslik, Dock = DockStyle.Fill, Font = Tema.FontHeadline(14f),
            ForeColor = Tema.OnCard, TextAlign = ContentAlignment.MiddleLeft
        };
        _ust.Controls.Add(_baslik);
        foreach (var k in sagda)
        {
            _ust.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 10.Px() });
            k.Dock = DockStyle.Right;
            _ust.Controls.Add(k);
        }
        Controls.Add(_ust);
    }

    public void Baslik(string metin) => _baslik!.Text = metin;

    /// <summary>İçerik dışında kalan yükseklik: başlık ve iç boşluklar.</summary>
    public int CerceveBoyu => Padding.Vertical + (_ust?.Height ?? 0);

    /// <summary>Parçaları yukarıdan aşağıya dizer; kart yüksekliği içeriğe göre belirlenir.</summary>
    public Kart Diz(params Control[] parcalar)
    {
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _esnek = parcalar.OfType<EsnekBosluk>().FirstOrDefault() ?? new EsnekBosluk(0);
        foreach (var p in parcalar.Contains(_esnek) ? parcalar : [.. parcalar, _esnek])
        {
            p.Dock = DockStyle.Top;
            Controls.Add(p);
            p.BringToFront();
        }
        return this;
    }

    /// <summary><see cref="Diz"/> ile kurulan kartın uzatılmamış yüksekliği.</summary>
    public int DogalBoy => PreferredSize.Height - (_esnek?.Ek ?? 0);

    /// <summary>Kartı verilen yüksekliğe uzatır; içeriğinden kısa olamaz.</summary>
    public void Esnet(int boy) => _esnek?.Esnet(boy - DogalBoy);

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        _ust?.SendToBack(); // Başlık her zaman en üstte yerleşir
    }

    /// <summary>Dar kartta arama kutusu kısalır, başlık kesilmez.</summary>
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_ust?.Controls.OfType<GirdiKutusu>().FirstOrDefault() is not { } arama) return;
        var baslik = TextRenderer.MeasureText(_baslik!.Text, _baslik.Font).Width + 6.Px();
        var digerleri = _ust.Controls.Cast<Control>().Where(c => c != arama && c != _baslik).Sum(c => c.Width);
        arama.Width = Math.Clamp(Width - Padding.Horizontal - baslik - digerleri, 120.Px(), 290.Px());
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var yol = Tema.KartZemini(e.Graphics, Size, Parent?.BackColor ?? Tema.Surface, BackColor);
    }
}
