using DevExpress.XtraEditors;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Sepet satırları: adet artırma, azaltma ve satır toplamı. Adet stoktan fazla olamaz.</summary>
public class SepetPaneli : KaydirmaliPanel
{
    private readonly List<(Urun Urun, int Adet)> _kalemler = [];
    private readonly BosDurum _bos;

    public event Action? Degisti;

    /// <summary>Satırların toplam yüksekliği; boşken kısa bir açıklama alanı.</summary>
    public int IcerikBoyu => Bos ? 164.Px() : _kalemler.Count * SatirBoyu;

    private static int SatirBoyu => 70.Px();

    public SepetPaneli(string bosMesaj)
    {
        _bos = new BosDurum(Simge.Sepet, bosMesaj);
        Ciz();
    }

    public bool Bos => _kalemler.Count == 0;
    public decimal Toplam => _kalemler.Sum(x => x.Adet * x.Urun.BirimFiyat);
    public int AdetToplami => _kalemler.Sum(x => x.Adet);
    public List<(int UrunId, int Adet)> Kalemler => _kalemler.Select(x => (x.Urun.Id, x.Adet)).ToList();

    public void Ekle(Urun urun) => AdetDegistir(urun, 1);

    public void Temizle()
    {
        _kalemler.Clear();
        Ciz();
    }

    private void AdetDegistir(Urun urun, int fark)
    {
        var i = _kalemler.FindIndex(x => x.Urun.Id == urun.Id);
        var adet = Math.Min((i < 0 ? 0 : _kalemler[i].Adet) + fark, urun.StokAdedi);
        if (adet <= 0) { if (i >= 0) _kalemler.RemoveAt(i); }
        else if (i < 0) _kalemler.Add((urun, adet));
        else _kalemler[i] = (urun, adet);
        Ciz();
    }

    private void Ciz()
    {
        SuspendLayout();
        foreach (var eski in Controls.Cast<Control>().Where(x => x != _bos).ToList()) eski.Dispose();
        Controls.Clear();
        if (Bos) Controls.Add(_bos);
        foreach (var (urun, adet) in _kalemler)
        {
            var satir = Satir(urun, adet);
            Controls.Add(satir);
            satir.BringToFront();
        }
        ResumeLayout();
        Degisti?.Invoke();
    }

    private TableLayoutPanel Satir(Urun urun, int adet)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Top, Height = SatirBoyu, ColumnCount = 5, RowCount = 1 };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var en in new[] { 40, 36, 40, 88 }) t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, en.Px()));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        t.Controls.Add(Yazi($"{urun.Ad}\n{Metin.Para(urun.BirimFiyat)}", ContentAlignment.MiddleLeft), 0, 0);
        t.Paint += (_, e) =>
        {
            using var kalem = new Pen(Tema.Cizgi);
            e.Graphics.DrawLine(kalem, 0, t.Height - 1, t.Width, t.Height - 1);
        };
        t.Controls.Add(Dugme("−", () => AdetDegistir(urun, -1)), 1, 0);
        t.Controls.Add(Yazi(adet.ToString(), ContentAlignment.MiddleCenter), 2, 0);
        var arti = Dugme("+", () => AdetDegistir(urun, 1));
        arti.Enabled = adet < urun.StokAdedi;
        t.Controls.Add(arti, 3, 0);
        t.Controls.Add(Yazi(Metin.Para(adet * urun.BirimFiyat), ContentAlignment.MiddleRight), 4, 0);
        return t;
    }

    private static Etiket Yazi(string metin, ContentAlignment hiza) => new()
    {
        Text = metin, Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = hiza,
        Font = Tema.FontLabel(10.5f), ForeColor = Tema.OnCard
    };

    private static SimpleButton Dugme(string metin, Action tikla)
    {
        var b = new YuvarlakDugme { Text = metin, Size = new Size(38.Px(), 38.Px()), Anchor = AnchorStyles.None, Margin = Padding.Empty };
        Tema.StyleGhostButton(b);
        b.Click += (_, _) => tikla();
        return b;
    }
}
