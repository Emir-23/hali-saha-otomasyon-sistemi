using System.ComponentModel;
using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using HaliSaha.Business.Models;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>
/// Sayfanın ortasında akan sohbet: sorular sağda yeşil balon, cevaplar solda beyaz kart. Yeni mesaj gelince aşağı kayar.
/// </summary>
public class SohbetAkisi : KaydirmaliPanel
{
    /// <summary>Geniş ekranda satırlar okunur uzunlukta kalsın diye sohbetin en çok kaplayacağı genişlik (%100 ölçekte piksel).</summary>
    public const int SutunEni = 920;

    private readonly List<Balon> _balonlar = [];
    private int _adet;

    /// <summary>Cevabın altına konacak düğmeler, ör. cevapta adı geçen sayfayı açan düğme.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<SohbetMesaji, IEnumerable<SimpleButton>> Dugmeler { get; set; } = _ => [];

    public void Goster(IReadOnlyList<SohbetMesaji> mesajlar, bool bekliyor)
    {
        SuspendLayout();
        var kalan = mesajlar.Count < _adet ? 0 : _adet; // Yalnızca yeni mesajlar eklenir; sohbet silindiyse baştan
        foreach (var eski in _balonlar.Skip(kalan)) eski.Dispose();
        _balonlar.RemoveRange(kalan, _balonlar.Count - kalan);
        foreach (var m in mesajlar.Skip(kalan)) Ekle(new Balon(this, m, m.Kullanicidan || m.Hata ? [] : [.. Dugmeler(m)]));
        _adet = mesajlar.Count;
        if (bekliyor) Ekle(new Balon(this, null, []));
        ResumeLayout();
        if (IsHandleCreated) BeginInvoke(AsagiKaydir);
    }

    private void Ekle(Balon b)
    {
        _balonlar.Add(b);
        Controls.Add(b);
        b.BringToFront();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (IsHandleCreated) BeginInvoke(AsagiKaydir);
    }

    /// <summary>Sona kayar; son cevap ekrana sığmıyorsa sorusu üstte kalır ki okumaya baştan başlansın.</summary>
    private void AsagiKaydir()
    {
        if (IsDisposed) return;
        var soruUstu = _balonlar.TakeWhile(b => b != _balonlar.LastOrDefault(x => x.Kullanicidan)).Sum(b => b.Height);
        AutoScrollPosition = new Point(0, Math.Max(0, Math.Min(soruUstu, _balonlar.Sum(b => b.Height) - ClientSize.Height)));
    }

    private sealed class Balon : Control
    {
        private readonly SohbetAkisi _akis;
        private readonly SohbetMesaji? _mesaj;
        private readonly SimpleButton[] _dugmeler;
        private readonly System.Windows.Forms.Timer? _nokta;
        private CevapYerlesimi? _yerlesim;
        private int _yerlesimEni, _adim;

        /// <param name="mesaj">Boşsa cevabın hazırlandığını gösteren üç nokta çizilir.</param>
        public Balon(SohbetAkisi akis, SohbetMesaji? mesaj, SimpleButton[] dugmeler)
        {
            (_akis, _mesaj, _dugmeler) = (akis, mesaj, dugmeler);
            Dock = DockStyle.Top;
            Text = mesaj?.Metin ?? "Cevap hazırlanıyor";
            BackColor = Tema.SurfaceCard; // İçindeki düğmeler kartın üzerinde durur
            Controls.AddRange(dugmeler);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            if (mesaj is not null) return;
            _nokta = new() { Interval = 350, Enabled = true };
            _nokta.Tick += (_, _) => { _adim++; Invalidate(); };
        }

        public bool Kullanicidan => _mesaj?.Kullanicidan == true;

        private static int YanPay => 22.Px();
        private static int Isaret => 38.Px();
        private int UstPay => (Kullanicidan ? 11 : 17).Px();
        private Color Zemin => Kullanicidan ? Tema.Primary : _mesaj?.Hata == true ? Tema.SariZemin : Tema.SurfaceCard;

        /// <summary>Sohbetin ortalanmış sütunu. Kaydırma çubuğu çıkınca yerinden oynamaz.</summary>
        private (int Sol, int En) Sutun
        {
            get
            {
                var en = Math.Min(SutunEni.Px(), _akis.Width) - 10.Px(); // Yazı kutusunun görünen kenarlarıyla hizalı
                return (Math.Max(0, Math.Min((_akis.Width - en) / 2, Width - en)), en);
            }
        }

        /// <summary>Balonun yeri ve içindeki yazı.</summary>
        private (Rectangle Kutu, CevapYerlesimi? Yazi) Yerlestir()
        {
            var (sol, sutunEni) = Sutun;
            if (_mesaj is null) return (new Rectangle(sol + Isaret + 14.Px(), 0, 44.Px() + 2 * YanPay, 20.Px() + 2 * UstPay), null);
            var enCok = Math.Max(80, (Kullanicidan ? sutunEni * 3 / 4 : sutunEni - Isaret - 14.Px()) - 2 * YanPay);
            if (_yerlesim is null || _yerlesimEni != enCok)
                (_yerlesim, _yerlesimEni) = (new CevapYerlesimi(_mesaj.Metin, enCok, Kullanicidan ? Color.White : _mesaj.Hata ? Tema.SariYazi : Tema.OnCard), enCok);
            var dugmeEni = _dugmeler.Sum(d => d.Width) + Math.Max(0, _dugmeler.Length - 1) * 8.Px();
            var en = Math.Min(enCok, Math.Max(_yerlesim.Boy.Width, dugmeEni)) + 2 * YanPay;
            var boy = _yerlesim.Boy.Height + 2 * UstPay + (_dugmeler.Length > 0 ? 14.Px() + _dugmeler[0].Height : 0);
            return (new Rectangle(Kullanicidan ? sol + sutunEni - en - 1 : sol + Isaret + 14.Px(), 0, en, boy), _yerlesim);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            var (kutu, yazi) = Yerlestir();
            Height = kutu.Height + 20.Px();
            var x = kutu.X + YanPay;
            foreach (var d in _dugmeler)
            {
                d.Location = new Point(x, kutu.Y + UstPay + yazi!.Boy.Height + 14.Px());
                x += d.Width + 8.Px();
            }
            base.OnSizeChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_akis.BackColor);
            var (kutu, yazi) = Yerlestir();
            if (!Kullanicidan)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var daire = new Rectangle(Sutun.Sol, 6.Px(), Isaret, Isaret);
                using (var yesil = new SolidBrush(Tema.Primary)) g.FillEllipse(yesil, daire);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                Simge.Ciz(g, Simge.Fikir, Rectangle.Inflate(daire, -10.Px(), -10.Px()), Color.White);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var yol = Simge.Yuvarlak(kutu, 18.Px()))
            {
                using var firca = new SolidBrush(Zemin);
                g.FillPath(firca, yol);
                if (!Kullanicidan && _mesaj?.Hata != true)
                {
                    using var kalem = new Pen(Tema.Cizgi);
                    g.DrawPath(kalem, yol);
                }
            }
            if (yazi is not null)
            {
                yazi.Ciz(g, new Point(kutu.X + YanPay, kutu.Y + UstPay), kutu.Width - 2 * YanPay);
                return;
            }
            for (var i = 0; i < 3; i++)
            {
                using var nokta = new SolidBrush(_adim % 3 == i ? Tema.Primary : Tema.Vurgu);
                g.FillEllipse(nokta, kutu.X + YanPay + i * 16.Px(), kutu.Y + kutu.Height / 2 - 4.Px(), 8.Px(), 8.Px());
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _nokta?.Dispose();
            base.Dispose(disposing);
        }
    }
}
