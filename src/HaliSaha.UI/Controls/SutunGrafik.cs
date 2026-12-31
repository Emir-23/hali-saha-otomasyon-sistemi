using DevExpress.Utils;
using DevExpress.XtraCharts;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Tek serili, temaya uygun sütun grafik (DevExpress ChartControl).</summary>
public class SutunGrafik : ChartControl
{
    private readonly Series _seri = new("Veri", ViewType.Bar);
    private readonly BosDurum _bos;

    /// <param name="desen">Değer biçimi, ör. "{V:N0} ₺".</param>
    /// <param name="bosMesaj">Bütün değerler sıfırken grafik yerine görünen yazı.</param>
    public SutunGrafik(string desen, string bosMesaj)
    {
        _bos = new BosDurum(Simge.Grafik, bosMesaj) { Visible = false };
        Dock = DockStyle.Fill;
        BackColor = Tema.SurfaceCard;
        BorderOptions.Visibility = DefaultBoolean.False;
        Legend.Visibility = DefaultBoolean.False;
        AutoLayout = false; // Küçük alanda eksen etiketlerini gizlemesin
        AnimationStartMode = ChartAnimationMode.None;

        _seri.ArgumentScaleType = ScaleType.Qualitative;
        _seri.CrosshairLabelPattern = "{A}: " + desen;
        _seri.LabelsVisibility = DefaultBoolean.False; // Değer eksenden ve ipucundan okunur
        Series.Add(_seri);

        var gorunum = (SideBySideBarSeriesView)_seri.View;
        gorunum.Color = Tema.Primary;
        gorunum.FillStyle.FillMode = FillMode.Solid;
        gorunum.Border.Visibility = DefaultBoolean.False;
        gorunum.BarWidth = 0.5;

        var d = (XYDiagram)Diagram;
        d.DefaultPane.BackColor = Tema.SurfaceCard;
        d.DefaultPane.BorderVisible = false;
        d.AxisX.Label.TextColor = Tema.OnCardMuted;
        d.AxisX.Label.Font = d.AxisY.Label.Font = Tema.FontBody(9.5f);
        d.AxisX.Label.ResolveOverlappingOptions.AllowStagger = d.AxisX.Label.ResolveOverlappingOptions.AllowRotate = false;
        d.AxisX.QualitativeScaleOptions.AutoGrid = false;
        d.AxisX.Tickmarks.Visible = false;
        d.AxisX.Tickmarks.MinorVisible = false;
        d.AxisX.Color = Tema.Cizgi;
        d.AxisY.Label.TextColor = Tema.OnCardMuted;
        d.AxisY.Label.TextPattern = desen;
        d.AxisY.Tickmarks.Visible = false;
        d.AxisY.Tickmarks.MinorVisible = false;
        d.AxisY.Color = Tema.SurfaceCard;
        d.AxisY.GridLines.Color = Tema.Cizgi;
        d.AxisY.GridLines.Visible = true;
        d.AxisY.WholeRange.AlwaysShowZeroLevel = true;
        SizeChanged += (_, _) => EtiketleriSeyrelt();
    }

    /// <summary>Tarihler tek sırada ve eşit aralıkla yazılır; yer darsa iki, üç günde bir görünür.</summary>
    private void EtiketleriSeyrelt()
    {
        var sigan = Math.Max(1, (Width - 100.Px()) / 58.Px());
        ((XYDiagram)Diagram).AxisX.QualitativeScaleOptions.GridSpacing = Math.Max(1, (int)Math.Ceiling(_seri.Points.Count / (double)sigan));
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        Parent?.Controls.Add(_bos);
    }

    public void Doldur(IReadOnlyCollection<(string Ad, double Deger)> veri)
    {
        _bos.Visible = veri.All(x => x.Deger == 0);
        Visible = !_bos.Visible;
        _seri.Points.BeginUpdate();
        _seri.Points.Clear();
        foreach (var (ad, deger) in veri)
            _seri.Points.Add(new SeriesPoint(ad, deger));
        _seri.Points.EndUpdate();
        EtiketleriSeyrelt();
    }
}
