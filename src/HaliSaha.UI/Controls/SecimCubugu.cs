using System.Drawing.Drawing2D;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Yan yana duran, tek biri seçilebilen seçenekler: dönem, kategori, ödeme türü gibi.</summary>
public class SecimCubugu<T> : TableLayoutPanel where T : notnull
{
    private readonly List<(T Deger, YuvarlakDugme Dugme)> _dugmeler = [];
    private readonly bool _esit, _ayrik;
    private bool _secimVar = true;

    public event Action<T>? Secildi;

    public T Secili { get; private set; }

    /// <param name="esit">true: seçenekler bulunduğu genişliği eşit paylaşır.</param>
    /// <param name="ayrik">true: her seçenek ayrı bir kutu gibi görünür (saha, gün seçimi).</param>
    public SecimCubugu(IEnumerable<(string Ad, T Deger)> secenekler, bool esit = false, bool ayrik = false)
    {
        (_esit, _ayrik) = (esit, ayrik);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Height = 46.Px();
        Margin = Padding.Empty;
        if (!ayrik) Padding = new Padding(4.Px());
        RowCount = 1;
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        foreach (var (ad, deger) in secenekler)
        {
            var b = new YuvarlakDugme { Text = ad, Dock = DockStyle.Fill, Margin = new Padding(0, 0, ayrik ? 10.Px() : 2.Px(), 0) };
            b.Click += (_, _) => Sec(deger);
            ColumnStyles.Add(esit ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.Absolute, 1));
            Controls.Add(b, _dugmeler.Count, 0);
            _dugmeler.Add((deger, b));
        }
        ColumnCount = _dugmeler.Count;
        _dugmeler[^1].Dugme.Margin = Padding.Empty;
        Secili = _dugmeler[0].Deger;
        BackColor = Tema.SurfaceCardSubtle;
        Boya();
    }

    // Çubuk karta mı sayfaya mı konduğuna göre renk alır; yerleşim panelleri kartın rengini devraldığı için o da izlenir.
    protected override void OnParentBackColorChanged(EventArgs e)
    {
        base.OnParentBackColorChanged(e);
        RengiAyarla();
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        RengiAyarla();
    }

    private void RengiAyarla()
    {
        if (Parent is null) return;
        BackColor = _ayrik ? Parent.BackColor : Parent.BackColor == Tema.Surface ? Tema.Vurgu : Tema.SurfaceCardSubtle;
        Boya();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Surface);
        if (_ayrik) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = Simge.Yuvarlak(new Rectangle(0, 0, Width - 1, Height - 1), 15.Px());
        using var firca = new SolidBrush(BackColor);
        e.Graphics.FillPath(firca, yol);
    }

    public void Sec(T deger, bool bildir = true)
    {
        Secili = deger;
        _secimVar = true;
        Boya();
        if (bildir) Secildi?.Invoke(deger);
    }

    /// <summary>Hiçbiri seçili görünmesin (ör. tarih elle değiştirildi).</summary>
    public void SecimiKaldir()
    {
        _secimVar = false;
        Boya();
    }

    public void YaziDegistir(T deger, string ad)
    {
        _dugmeler.First(x => x.Deger.Equals(deger)).Dugme.Text = ad;
        Boya();
    }

    private void Boya()
    {
        foreach (var (deger, b) in _dugmeler)
            Tema.StyleSecenek(b, _secimVar && deger.Equals(Secili), _ayrik, BackColor);
        if (_esit) return;
        var toplam = Padding.Horizontal;
        for (var i = 0; i < _dugmeler.Count; i++)
        {
            var en = Math.Max(70.Px(), TextRenderer.MeasureText(_dugmeler[i].Dugme.Text, Tema.FontKalin(10.5f)).Width + 32.Px());
            ColumnStyles[i].Width = en;
            toplam += en;
        }
        Width = toplam;
    }
}
