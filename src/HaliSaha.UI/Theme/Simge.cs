using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace HaliSaha.UI.Theme;

/// <summary>Windows'un simge yazı tipinden ve çizimden üretilen, ölçeğe göre net görünen simgeler.</summary>
public static class Simge
{
    public const string AnaSayfa = "\uE80F", Takvim = "\uE787", Kisiler = "\uE716", Kisi = "\uE77B",
        Sepet = "\uE7BF", Kutu = "\uE7B8", Kasa = "\uE8EF", Kart = "\uE8C7", Grafik = "\uE9D2", Fikir = "\uEA80",
        Ayar = "\uE713", Cikis = "\uF3B1", Arti = "\uE710", Sil = "\uE74D", Kaydet = "\uE74E",
        Sol = "\uE76B", Sag = "\uE76C", Onay = "\uE73E", Kapat = "\uE711", Saat = "\uE823",
        Yazdir = "\uE749", Indir = "\uE896", Anahtar = "\uE8D7", Icecek = "\uEC32",
        Degisim = "\uE8AB", Liste = "\uE8FD", Yukari = "\uE74A";

    /// <summary>Yazı tipinde olmayan, elle çizilen saha simgesi.</summary>
    public const string Saha = "saha";

    public const string Lira = "₺";

    private static readonly string YaziTipi = new InstalledFontCollection().Families
        .Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

    /// <param name="boyut">%100 ölçekteki piksel boyutu.</param>
    public static Bitmap Ciz(string kod, int boyut, Color renk)
    {
        var px = boyut.Px();
        var resim = new Bitmap(px, px);
        using var g = Graphics.FromImage(resim);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Ciz(g, kod, new Rectangle(0, 0, px, px), renk);
        return resim;
    }

    public static void Ciz(Graphics g, string kod, Rectangle alan, Color renk)
    {
        if (kod == Saha)
        {
            SahaCiz(g, alan, renk);
            return;
        }

        using var yazi = new Font(kod == Lira ? "Segoe UI Semibold" : YaziTipi, alan.Height * (kod == Lira ? 1.05f : 0.9f), FontStyle.Regular, GraphicsUnit.Pixel);
        using var firca = new SolidBrush(renk);
        using var bicim = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.NoWrap
        };
        g.DrawString(kod, yazi, firca, alan, bicim);
    }

    /// <summary>Yumuşak renkli kare içinde simge; kartların, listelerin ve sayfa başlığının ortak işareti.</summary>
    public static void Kutucuk(Graphics g, string kod, Rectangle alan, Color zemin, Color renk)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var yol = Yuvarlak(alan, alan.Height * 3 / 10))
        using (var firca = new SolidBrush(zemin))
            g.FillPath(firca, yol);
        var pay = (int)(alan.Height * 0.26f);
        Ciz(g, kod, Rectangle.Inflate(alan, -pay, -pay), renk);
    }

    /// <summary>Adın baş harfleriyle yuvarlak kişi işareti. Aynı kişi hep aynı renkte görünür.</summary>
    public static void Avatar(Graphics g, string ad, Rectangle alan)
    {
        var renkler = new[]
        {
            (Color.FromArgb(0xD5, 0xEF, 0xE1), Tema.YesilYazi), (Tema.MaviZemin, Tema.MaviYazi),
            (Tema.SariZemin, Tema.SariYazi), (Color.FromArgb(0xE8, 0xE7, 0xFB), Color.FromArgb(0x41, 0x3E, 0x8F))
        };
        var (zemin, yazi) = renkler[ad.Sum(x => x) % renkler.Length];
        var parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var harfler = parcalar.Length == 0 ? "?" : parcalar.Length == 1 ? parcalar[0][..1] : $"{parcalar[0][0]}{parcalar[^1][0]}";
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var firca = new SolidBrush(zemin)) g.FillEllipse(firca, alan);
        using var font = new Font(Tema.FontKalin().FontFamily, alan.Height * 0.35f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var kalem = new SolidBrush(yazi);
        using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(harfler, font, kalem, RectangleF.Inflate(alan, 4, 0), bicim);
    }

    private static void SahaCiz(Graphics g, RectangleF a, Color renk)
    {
        var kalin = Math.Max(1.2f, a.Width / 13f);
        using var kalem = new Pen(renk, kalin);
        var r = RectangleF.Inflate(a, -kalin, -a.Height * 0.16f);
        var orta = r.X + r.Width / 2;
        var cap = r.Height * 0.38f;
        var kale = r.Width * 0.16f;
        g.DrawRectangle(kalem, r.X, r.Y, r.Width, r.Height);
        g.DrawLine(kalem, orta, r.Y, orta, r.Bottom);
        g.DrawEllipse(kalem, orta - cap / 2, r.Y + r.Height / 2 - cap / 2, cap, cap);
        g.DrawRectangle(kalem, r.X, r.Y + r.Height * 0.28f, kale, r.Height * 0.44f);
        g.DrawRectangle(kalem, r.Right - kale, r.Y + r.Height * 0.28f, kale, r.Height * 0.44f);
    }

    public static string Kategori(string? kategori) => kategori switch
    {
        "İçecek" => Icecek,
        "Kiralama" => Degisim,
        _ => Kutu
    };

    /// <summary>Ürün türünün rengi: içecek mavi, kiralama sarı, ekipman yeşil.</summary>
    public static (Color Zemin, Color Renk) KategoriRengi(string? kategori) => kategori switch
    {
        "İçecek" => (Tema.MaviZemin, Tema.MaviYazi),
        "Kiralama" => (Tema.SariZemin, Tema.SariYazi),
        _ => (Tema.YesilZemin, Tema.YesilYazi)
    };

    /// <summary>Köşeleri yuvarlatılmış dikdörtgen yolu.</summary>
    public static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
    {
        var yol = new GraphicsPath();
        var d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { yol.AddRectangle(r); return yol; }
        yol.AddArc(r.X, r.Y, d, d, 180, 90);
        yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        yol.CloseFigure();
        return yol;
    }
}
