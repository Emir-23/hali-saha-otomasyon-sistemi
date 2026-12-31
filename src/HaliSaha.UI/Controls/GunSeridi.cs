using System.Drawing.Drawing2D;
using HaliSaha.Data.Entities;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>
/// Bugünün saat saat doluluğu: her saha bir yol, dolu saatler yolun üzerinde renkli blok. Boş saate tıklanınca yeni kayıt, dolu saate tıklanınca ayrıntı istenir.
/// </summary>
public class GunSeridi : Control
{
    private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
    private List<Saha> _sahalar = [];
    private List<Rezervasyon> _kayitlar = [];
    private (int Satir, int Saat)? _uzerinde;
    private readonly Font _kalin = Tema.FontKalin(11f), _ince = Tema.FontBody(10f);

    public event Action<Saha, TimeSpan>? BosSecildi;
    public event Action<Rezervasyon>? DoluSecildi;

    public GunSeridi()
    {
        Dock = DockStyle.Fill;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    private static int Sol => 146.Px();
    private static int Ust => 32.Px();
    private static int SatirBoyu => 72.Px();
    /// <summary>Geçmiş saatler yer kaplamasın diye çizelge şu anki saatten başlar; en az 9 saat gösterir.</summary>
    private int Ilk => _sahalar.Count == 0 ? 9 : Math.Max((int)_sahalar.Min(x => x.AcilisSaati).TotalHours, Math.Min(DateTime.Now.Hour, Son - 9));
    private int Son => _sahalar.Count == 0 ? 23 : (int)Math.Ceiling(_sahalar.Max(x => x.KapanisSaati).TotalHours);
    private float SaatEni => (Width - Sol - 10.Px()) / (float)Math.Max(1, Son - Ilk);

    /// <summary>Bugün hâlâ satılabilecek saatlerin toplamı.</summary>
    public int BosSaat => Enumerable.Range(0, _sahalar.Count).Sum(BosSaatSayisi);

    private int BosSaatSayisi(int satir) => Enumerable.Range(Ilk, Son - Ilk).Count(s => Bos(satir, s));

    public int IcerikBoyu => Ust + Math.Max(1, _sahalar.Count) * SatirBoyu;

    public void Goster(List<Saha> sahalar, IEnumerable<Rezervasyon> bugun)
    {
        _sahalar = sahalar;
        _kayitlar = bugun.Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
        Invalidate();
    }

    private Rectangle Kutu(int satir, double bas, double bit) => new(
        Sol + 5.Px() + (int)((bas - Ilk) * SaatEni) + 1, Ust + satir * SatirBoyu + 11.Px(), (int)((bit - bas) * SaatEni) - 2, SatirBoyu - 22.Px());

    private Rezervasyon? Kayit(int satir, int saat) => _kayitlar.FirstOrDefault(r =>
        r.SahaId == _sahalar[satir].Id && r.BaslangicSaati.TotalHours <= saat && r.BitisSaati.TotalHours > saat);

    private bool Bos(int satir, int saat) => Kayit(satir, saat) is null && DateTime.Today.AddHours(saat) > DateTime.Now
        && _sahalar[satir].AcilisSaati.TotalHours <= saat && _sahalar[satir].KapanisSaati.TotalHours >= saat + 1;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var (satir, saat) = ((e.Y - Ust) / SatirBoyu, Ilk + (int)((e.X - Sol - 5.Px()) / SaatEni));
        (int, int)? yeni = e.X >= Sol + 5.Px() && e.Y >= Ust && satir < _sahalar.Count && saat < Son && (Bos(satir, saat) || Kayit(satir, saat) is not null) ? (satir, saat) : null;
        if (yeni == _uzerinde) return;
        _uzerinde = yeni;
        Cursor = yeni is null ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = null;
        Invalidate();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (_uzerinde is not var (satir, saat)) return;
        if (Kayit(satir, saat) is { } r) DoluSecildi?.Invoke(r);
        else BosSecildi?.Invoke(_sahalar[satir], TimeSpan.FromHours(saat));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.SurfaceCard);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        for (var saat = Ilk; saat < Son; saat++)
            TextRenderer.DrawText(g, $"{saat:00}:00", _ince, new Rectangle(Kutu(0, saat, saat + 1).X + 2, 0, (int)SaatEni, Ust - 4.Px()),
                saat == DateTime.Now.Hour ? Tema.Primary : Tema.OnCardMuted, Bicim);

        for (var i = 0; i < _sahalar.Count; i++)
        {
            var saha = _sahalar[i];
            var y = Ust + i * SatirBoyu;
            var bosSaat = BosSaatSayisi(i);
            TextRenderer.DrawText(g, saha.Ad, _kalin, new Rectangle(0, y + 11.Px(), Sol - 8.Px(), 25.Px()), Tema.OnCard, Bicim);
            TextRenderer.DrawText(g, bosSaat == 0 ? "Boş saat yok" : $"{bosSaat} saat boş", _ince, new Rectangle(0, y + 36.Px(), Sol - 8.Px(), 22.Px()), Tema.OnCardMuted, Bicim);

            Doldur(g, new Rectangle(Sol, y + 6.Px(), Width - Sol - 1, SatirBoyu - 12.Px()), Tema.SurfaceCardSubtle, 17);
            for (var saat = Ilk; saat < Son; saat++) // Boş saatler beyaz kutu; geçen ve kapalı saatler gri kalır
            {
                if (!Bos(i, saat)) continue;
                var secili = _uzerinde == (i, saat);
                var kutu = Rectangle.Inflate(Kutu(i, saat, saat + 1), -1.Px(), 0);
                Doldur(g, kutu, secili ? Color.FromArgb(0xCD, 0xEA, 0xDA) : Tema.SurfaceCard, 13);
                var arti = secili ? 18.Px() : 14.Px();
                Simge.Ciz(g, Simge.Arti, new Rectangle(kutu.X + (kutu.Width - arti) / 2, kutu.Y + (kutu.Height - arti) / 2, arti, arti), secili ? Tema.YesilYazi : Color.FromArgb(0x9C, 0xC9, 0xB2));
            }
            foreach (var r in _kayitlar.Where(x => x.SahaId == saha.Id && x.BitisSaati.TotalHours > Ilk)) BlokCiz(g, i, r);
        }
    }

    private void BlokCiz(Graphics g, int satir, Rezervasyon r)
    {
        var durum = Metin.Durum(r);
        var kutu = Kutu(satir, Math.Max(Ilk, r.BaslangicSaati.TotalHours), r.BitisSaati.TotalHours);
        var (zemin, yazi) = Rozet.BlokRengi(Metin.DurumRengi(durum));
        var parlak = _uzerinde is var (s, h) && s == satir && Kayit(satir, h) == r;
        Doldur(g, kutu, parlak ? Tema.Karistir(zemin, yazi, 0.12f) : zemin, 13);

        var ad = r.Musteri.AdSoyad;
        var parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var ic = Rectangle.Inflate(kutu, kutu.Width < 90.Px() ? -8.Px() : -11.Px(), 0);
        bool Sigar(string metin, Font f) => TextRenderer.MeasureText(metin, f, Size.Empty, TextFormatFlags.NoPadding).Width <= ic.Width;
        var kalin = Tema.FontKalin(parcalar.All(p => Sigar(p, Tema.FontKalin(10f))) ? 10f : 9f);
        // Geniş blokta ad ve ödeme durumu, darda ad ile soyad alt alta, çok darda yalnızca baş harfler yazılır.
        var (ust, alt) = Sigar(ad, kalin) ? (ad, r.KalanTutar > 0 ? $"{Metin.Para(r.KalanTutar)} alınacak" : durum)
            : parcalar.All(p => Sigar(p, kalin)) ? (string.Join(' ', parcalar[..^1]), parcalar[^1])
            : (string.Concat(parcalar.Select(p => p[0])), "");
        if (alt == "")
        {
            TextRenderer.DrawText(g, ust, kalin, kutu, yazi, Bicim | TextFormatFlags.HorizontalCenter);
            return;
        }
        var orta = kutu.Y + kutu.Height / 2;
        TextRenderer.DrawText(g, ust, kalin, new Rectangle(ic.X, orta - 21.Px(), ic.Width, 21.Px()), yazi, Bicim);
        TextRenderer.DrawText(g, alt, ust == ad ? Tema.Sigan(alt, Tema.FontBody(9.5f), ic.Width) : kalin, new Rectangle(ic.X, orta - 1.Px(), ic.Width, 21.Px()), yazi, Bicim);
    }

    private static void Doldur(Graphics g, Rectangle r, Color renk, int kose)
    {
        using var yol = Simge.Yuvarlak(r, kose.Px());
        using var firca = new SolidBrush(renk);
        g.FillPath(firca, yol);
    }
}
