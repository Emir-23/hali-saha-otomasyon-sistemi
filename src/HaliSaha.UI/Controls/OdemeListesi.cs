using System.Drawing.Drawing2D;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Borcu olan maçlar: müşteri, saat ve ödemeyi almaya götüren düğme.</summary>
public class OdemeListesi : KaydirmaliPanel
{
    private readonly Action<Rezervasyon> _al;

    public OdemeListesi(Action<Rezervasyon> al) => _al = al;

    public void Goster(IReadOnlyCollection<Rezervasyon> borclular)
    {
        SuspendLayout();
        foreach (var eski in Controls.Cast<Control>().ToList()) eski.Dispose();
        if (borclular.Count == 0) Controls.Add(new BosDurum(Simge.Onay, "Bekleyen ödeme yok."));
        var satirlar = borclular.Select(r => new Satir(r, _al)).ToList();
        var en = satirlar.Select(x => x.DugmeEni).DefaultIfEmpty().Max(); // Düğmeler alt alta hizalı dursun
        foreach (var satir in satirlar)
        {
            satir.DugmeyiGenislet(en);
            Controls.Add(satir);
            satir.BringToFront();
        }
        ResumeLayout();
    }

    private sealed class Satir : Panel
    {
        private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        private readonly Rezervasyon _r;
        private readonly YuvarlakDugme _dugme;

        public Satir(Rezervasyon r, Action<Rezervasyon> al)
        {
            _r = r;
            Dock = DockStyle.Top;
            Height = 62.Px();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            _dugme = (YuvarlakDugme)UiChrome.Dugme($"{Metin.Para(r.KalanTutar)} al", DugmeTuru.Ikincil, () => al(r));
            _dugme.Height = 44.Px();
            Controls.Add(_dugme);
        }

        public int DugmeEni => _dugme.Width;
        public void DugmeyiGenislet(int en) => _dugme.Width = en;

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            _dugme?.SetBounds(Width - _dugme.Width, (Height - _dugme.Height) / 2, _dugme.Width, _dugme.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var kutu = 46.Px();
            var dar = Width < 300.Px();
            if (!dar) Simge.Avatar(g, _r.Musteri.AdSoyad, new Rectangle(0, (Height - kutu) / 2, kutu, kutu));
            var sol = dar ? 0 : kutu + 14.Px();
            var en = _dugme.Left - sol - 8.Px();
            var gun = _r.Tarih.Date == DateTime.Today ? "" : _r.Tarih.ToString("d MMM ", Metin.Tr);
            TextRenderer.DrawText(g, _r.Musteri.AdSoyad, Tema.Sigan(_r.Musteri.AdSoyad, Tema.FontKalin(), en, 9f), new Rectangle(sol, Height / 2 - 23.Px(), en, 24.Px()), Tema.OnCard, Bicim);
            var alt = $"{gun}{Metin.Saat(_r.BaslangicSaati)}, {_r.Saha.Ad}";
            TextRenderer.DrawText(g, alt, Tema.Sigan(alt, Tema.FontBody(10f), en), new Rectangle(sol, Height / 2 + 1.Px(), en, 22.Px()), Tema.OnCardMuted, Bicim);
        }
    }
}
