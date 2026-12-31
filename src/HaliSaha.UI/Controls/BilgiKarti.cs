using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Tek sayılık özet kartı: başlık, büyük değer ve kısa açıklama; sağ üstte simge. Tıklanınca ilgili ekrana götürebilir.</summary>
public class BilgiKarti : Kart
{
    private const TextFormatFlags Bicim = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
    private readonly string _baslik, _simge;
    private readonly Font _kucuk = Tema.FontBody(10.5f), _ust = Tema.FontLabel(11f), _buyuk = Tema.FontDisplay(24f);
    private readonly bool _vurgulu;
    private string _deger = "—", _alt = "";

    /// <param name="vurgulu">Sayfanın asıl rakamı: kart yeşil, yazılar beyaz olur.</param>
    public BilgiKarti(string baslik, string simge, Action? tikla = null, bool vurgulu = false)
    {
        (_baslik, _simge, _vurgulu) = (baslik, simge, vurgulu);
        if (vurgulu) BackColor = Tema.Primary;
        if (tikla is null) return;
        Cursor = Cursors.Hand;
        Click += (_, _) => tikla();
        MouseEnter += (_, _) => BackColor = vurgulu ? Tema.PrimaryUstu : Color.FromArgb(0xFA, 0xFC, 0xFB);
        MouseLeave += (_, _) => BackColor = vurgulu ? Tema.Primary : Tema.SurfaceCard;
    }

    public void Goster(string deger, string alt = "")
    {
        (_deger, _alt) = (deger, alt);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        // Dar kartta simge gizlenir, tutar tam okunur.
        var dar = Width < 240.Px();
        var sol = dar ? 20.Px() : Padding.Left;
        var en = Width - 2 * sol;
        var kutu = 44.Px();
        var ust = (Height - 98.Px()) / 2;
        var ustEn = dar ? en : en - kutu - 8.Px();
        var (yazi, soluk) = _vurgulu ? (Color.White, Tema.PrimarySoluk) : (Tema.OnCard, Tema.OnCardMuted);
        if (!dar) Simge.Kutucuk(g, _simge, new Rectangle(Width - sol - kutu, ust, kutu, kutu), _vurgulu ? Color.FromArgb(0x2B, 0x8D, 0x5F) : Tema.YesilZemin, _vurgulu ? Color.White : Tema.YesilYazi);
        TextRenderer.DrawText(g, _baslik, Tema.Sigan(_baslik, _ust, ustEn), new Rectangle(sol, ust, ustEn, 24.Px()), soluk, Bicim);
        TextRenderer.DrawText(g, _deger, Tema.Sigan(_deger, _buyuk, ustEn, 12f), new Rectangle(sol - 2.Px(), ust + 25.Px(), ustEn + 2.Px(), 46.Px()), yazi, Bicim);
        TextRenderer.DrawText(g, _alt, Tema.Sigan(_alt, _kucuk, en), new Rectangle(sol, ust + 74.Px(), en, 24.Px()), soluk, Bicim);
    }
}
