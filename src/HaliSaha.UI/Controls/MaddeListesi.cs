using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <param name="Rozet">Satırın sağında görünen kısa durum, ör. "Oynandı".</param>
public sealed record Madde(string Baslik, string Metin, string? Simge = null, RozetTuru Tur = RozetTuru.Gri, Action? Tikla = null, (string Yazi, RozetTuru Tur)? Rozet = null);

/// <summary>Simge, başlık ve açıklamadan oluşan satırlar. Uzun yazıda satır kendiliğinden uzar.</summary>
public class MaddeListesi : KaydirmaliPanel
{
    public void Goster(IEnumerable<Madde> maddeler)
    {
        SuspendLayout();
        foreach (var eski in Controls.Cast<Control>().ToList()) eski.Dispose();
        var ilk = true;
        foreach (var m in maddeler)
        {
            var satir = new Satir(m, !ilk);
            ilk = false;
            Controls.Add(satir);
            satir.BringToFront();
        }
        ResumeLayout();
    }

    private sealed class Satir : Control
    {
        private const TextFormatFlags Bicim = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        private readonly Madde _madde;
        private readonly bool _cizgi;
        private readonly Font _kalin = Tema.FontKalin(11f), _ince = Tema.FontBody(10.5f);
        private bool _uzerinde;

        public Satir(Madde madde, bool cizgi)
        {
            (_madde, _cizgi) = (madde, cizgi);
            Dock = DockStyle.Top;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw, true);
            if (madde.Tikla is null) return;
            Cursor = Cursors.Hand;
            Click += (_, _) => madde.Tikla();
            MouseEnter += (_, _) => { _uzerinde = true; Invalidate(); };
            MouseLeave += (_, _) => { _uzerinde = false; Invalidate(); };
        }

        private int Sol => _madde.Simge is null ? 0 : 60.Px();
        private int RozetEni => _madde.Rozet is { } r ? TextRenderer.MeasureText(r.Yazi, Tema.FontKalin(9f)).Width + 18.Px() : 0;
        private int SatirEni => Math.Max(40, Width - Sol - (_madde.Tikla is null ? 8 : 32).Px());
        private int BaslikEni => Math.Max(40, SatirEni - RozetEni);
        /// <summary>Açıklama rozetin yanına sığmıyorsa rozet başlığın hizasına çıkar, açıklama bütün satırı kullanır.</summary>
        private bool RozetUstte => RozetEni > 0 && TextRenderer.MeasureText(_madde.Metin, _ince).Width > BaslikEni;
        private int MetinEni => RozetUstte ? SatirEni : BaslikEni;
        private static int Olc(string yazi, Font f, int en) => yazi == "" ? 0 : TextRenderer.MeasureText(yazi, f, new Size(en, int.MaxValue), Bicim).Height;
        private int BaslikBoyu => Olc(_madde.Baslik, _kalin, BaslikEni);
        private int YaziBoyu => BaslikBoyu + Olc(_madde.Metin, _ince, MetinEni) + (_madde.Baslik == "" ? 0 : 2.Px());

        protected override void OnSizeChanged(EventArgs e)
        {
            Height = Math.Max(_madde.Simge is null ? 0 : 44.Px(), YaziBoyu) + 26.Px();
            base.OnSizeChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent!.BackColor);
            if (_cizgi)
            {
                using var kalem = new Pen(Tema.Cizgi);
                g.DrawLine(kalem, 0, 0, Width, 0);
            }
            if (_madde.Simge is { } s)
            {
                var (zemin, renk) = Rozet.Renk(_madde.Tur);
                Simge.Kutucuk(g, s, new Rectangle(0, (Height - 44.Px()) / 2, 44.Px(), 44.Px()), zemin, renk);
            }
            var ust = (Height - YaziBoyu) / 2;
            if (_madde.Rozet is { } r)
            {
                var y = RozetUstte ? ust + (BaslikBoyu - 28.Px()) / 2 : (Height - 28.Px()) / 2;
                Rozet.Ciz(g, new Rectangle(Width - RozetEni - (_madde.Tikla is null ? 2 : 28).Px(), y, RozetEni, 28.Px()), r.Yazi, Tema.FontKalin(9f), r.Tur);
            }
            if (_madde.Baslik != "")
            {
                var boy = BaslikBoyu;
                TextRenderer.DrawText(g, _madde.Baslik, _kalin, new Rectangle(Sol, ust, BaslikEni, boy), _uzerinde ? Tema.YesilYazi : Tema.OnCard, Bicim);
                ust += boy + 2.Px();
            }
            TextRenderer.DrawText(g, _madde.Metin, _ince, new Rectangle(Sol, ust, MetinEni, Height), _madde.Baslik == "" ? Tema.OnCard : Tema.OnCardMuted, Bicim);
            if (_madde.Tikla is not null)
                Simge.Ciz(g, Simge.Sag, new Rectangle(Width - 18.Px(), (Height - 14.Px()) / 2, 14.Px(), 14.Px()), _uzerinde ? Tema.YesilYazi : Tema.OnCardMuted);
        }
    }
}
