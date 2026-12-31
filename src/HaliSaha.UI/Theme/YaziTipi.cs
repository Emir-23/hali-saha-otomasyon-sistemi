using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace HaliSaha.UI.Theme;

public enum Kalinlik { Medium, SemiBold, Bold, ExtraBold }

/// <summary>
/// Uygulamanın içinde gelen Plus Jakarta Sans yazı tipi (SIL Open Font License). Bilgisayara kurulması gerekmez;
/// yüklenemezse Windows'un Segoe UI yazı tipi kullanılır.
/// </summary>
public static class YaziTipi
{
    private static readonly PrivateFontCollection Koleksiyon = new();
    private static readonly Dictionary<Kalinlik, FontFamily> Aileler = Yukle();
    private static readonly Dictionary<(string Aile, float Punto, FontStyle Stil), Font> Yazilar = [];

    [DllImport("gdi32.dll")]
    private static extern IntPtr AddFontMemResourceEx(IntPtr veri, uint boy, IntPtr ayrilmis, out uint adet);

    public static Font Al(Kalinlik kalinlik, float punto) => Aileler.TryGetValue(kalinlik, out var aile)
        ? Al(aile, punto, kalinlik == Kalinlik.Bold ? FontStyle.Bold : FontStyle.Regular)
        : Al(new FontFamily(kalinlik == Kalinlik.Medium ? "Segoe UI" : "Segoe UI Semibold"), punto, kalinlik >= Kalinlik.Bold ? FontStyle.Bold : FontStyle.Regular);

    /// <summary>Aynı yazı her çizimde yeniden oluşturulmaz.</summary>
    public static Font Al(FontFamily aile, float punto, FontStyle stil)
    {
        var anahtar = (aile.Name, punto, stil);
        if (!Yazilar.TryGetValue(anahtar, out var yazi)) Yazilar[anahtar] = yazi = new Font(aile, punto, stil);
        return yazi;
    }

    private static Dictionary<Kalinlik, FontFamily> Yukle()
    {
        foreach (var kalinlik in Enum.GetValues<Kalinlik>())
        {
            using var akis = typeof(YaziTipi).Assembly.GetManifestResourceStream($"PlusJakartaSans-{kalinlik}.ttf");
            if (akis is null) continue;
            var veri = new byte[akis.Length];
            akis.ReadExactly(veri);
            var bellek = Marshal.AllocHGlobal(veri.Length); // Yazı tipi uygulama kapanana kadar bellekte kalmalı
            Marshal.Copy(veri, 0, bellek, veri.Length);
            AddFontMemResourceEx(bellek, (uint)veri.Length, IntPtr.Zero, out _); // TextRenderer (GDI) için
            Koleksiyon.AddMemoryFont(bellek, veri.Length); // Graphics (GDI+) için
        }
        var aileler = Koleksiyon.Families.ToDictionary(x => x.Name);
        return Enum.GetValues<Kalinlik>()
            .Select(k => (k, Aile: aileler.GetValueOrDefault(k == Kalinlik.Bold ? "Plus Jakarta Sans" : $"Plus Jakarta Sans {k}")))
            .Where(x => x.Aile is not null).ToDictionary(x => x.k, x => x.Aile!);
    }
}
