using System.Drawing.Drawing2D;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Önümüzdeki maçlar: solda gün ve saat kutusu, yanında müşteri ve saha, sağda ödeme durumu. Tıklanınca rezervasyon açılır.</summary>
public class SiradakiMaclar : KaydirmaliPanel
{
    private readonly Action<Rezervasyon> _ac;

    public SiradakiMaclar(Action<Rezervasyon> ac) => _ac = ac;

    public void Goster(IReadOnlyCollection<Rezervasyon> maclar)
    {
        SuspendLayout();
        foreach (var eski in Controls.Cast<Control>().ToList()) eski.Dispose();
        if (maclar.Count == 0) Controls.Add(new BosDurum(Simge.Takvim, "Önümüzdeki 7 günde maç yok."));
        foreach (var r in maclar)
        {
            var satir = new Satir(r, _ac);
            Controls.Add(satir);
            satir.BringToFront();
        }
        ResumeLayout();
    }

    private sealed class Satir : Control
    {
        private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        private readonly Rezervasyon _r;
        private bool _uzerinde;

        public Satir(Rezervasyon r, Action<Rezervasyon> ac)
        {
            _r = r;
            Dock = DockStyle.Top;
            Height = 62.Px();
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Click += (_, _) => ac(r);
            MouseEnter += (_, _) => { _uzerinde = true; Invalidate(); };
            MouseLeave += (_, _) => { _uzerinde = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent!.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var oynaniyor = _r.BaslangicDateTime <= DateTime.Now;
            var (zemin, yazi) = oynaniyor ? (Tema.Primary, Color.White) : (_uzerinde ? Tema.PrimarySoluk : Tema.YesilZemin, Tema.YesilYazi);
            var kutu = new Rectangle(0, (Height - 50.Px()) / 2, 64.Px(), 50.Px());
            using (var yol = Simge.Yuvarlak(kutu, 13.Px()))
            using (var firca = new SolidBrush(zemin))
                g.FillPath(firca, yol);
            var gun = _r.Tarih.Date == DateTime.Today ? "Bugün" : _r.Tarih.Date == DateTime.Today.AddDays(1) ? "Yarın" : _r.Tarih.ToString("d MMM", Metin.Tr);
            TextRenderer.DrawText(g, gun, Tema.FontLabel(8.5f), new Rectangle(kutu.X, kutu.Y + 5.Px(), kutu.Width, 18.Px()), yazi, Bicim | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, Metin.Saat(_r.BaslangicSaati), Tema.FontKalin(11.5f), new Rectangle(kutu.X, kutu.Y + 21.Px(), kutu.Width, 24.Px()), yazi, Bicim | TextFormatFlags.HorizontalCenter);

            var sol = kutu.Right + 14.Px();
            var durum = oynaniyor ? "Oynanıyor" : Metin.Durum(_r);
            var rozetEn = TextRenderer.MeasureText(durum, Tema.FontKalin(9f)).Width + 18.Px();
            var en = Width - sol - 4.Px();
            // Dar kartta adın tamamı görünsün diye rozet düşer.
            if (TextRenderer.MeasureText(_r.Musteri.AdSoyad, Tema.FontKalin()).Width <= en - rozetEn - 8.Px())
            {
                Rozet.Ciz(g, new Rectangle(Width - rozetEn - 2.Px(), (Height - 28.Px()) / 2, rozetEn, 28.Px()), durum, Tema.FontKalin(9f), oynaniyor ? RozetTuru.Yesil : Metin.DurumRengi(durum));
                en -= rozetEn + 8.Px();
            }
            TextRenderer.DrawText(g, _r.Musteri.AdSoyad, Tema.Sigan(_r.Musteri.AdSoyad, Tema.FontKalin(), en, 9f), new Rectangle(sol, Height / 2 - 23.Px(), en, 24.Px()), _uzerinde ? Tema.YesilYazi : Tema.OnCard, Bicim);
            var alt = $"{_r.Saha.Ad}, {Metin.SaatAraligi(_r.BaslangicSaati, _r.BitisSaati)}";
            if (TextRenderer.MeasureText(alt, Tema.FontBody(10f)).Width > en) alt = _r.Saha.Ad;
            TextRenderer.DrawText(g, alt, Tema.Sigan(alt, Tema.FontBody(10f), en), new Rectangle(sol, Height / 2 + 1.Px(), en, 22.Px()), Tema.OnCardMuted, Bicim);
        }
    }
}
