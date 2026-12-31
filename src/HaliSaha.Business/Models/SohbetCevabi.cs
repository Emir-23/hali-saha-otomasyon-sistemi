using System.Text.RegularExpressions;

namespace HaliSaha.Business.Models;

/// <summary>Cevaptaki bir saat aralığı; fiyat yazılmamışsa boştur.</summary>
public sealed record CevapSaati(string Saat, string Fiyat);

/// <summary>Cevabın bir satırı. Saatler doluysa satır yalnızca saat ve fiyatlardan oluşur, Metin boştur.</summary>
public sealed record CevapSatiri(bool Madde, string Baslik, string Metin, IReadOnlyList<CevapSaati> Saatler);

/// <summary>Yapay zekânın düz yazı cevabını başlık, yazı ve saat parçalarına ayırır; ekran bunları ayrı ayrı biçimlendirir.</summary>
public static partial class SohbetCevabi
{
    private const string Fiyat = @"\d[\d.]*(?:,\d{2})?\s₺";

    /// <summary>"1.600 ₺" gibi bir tutar.</summary>
    [GeneratedRegex(Fiyat)]
    public static partial Regex FiyatDeseni();

    [GeneratedRegex($@"^(?<on>gündüz\s|akşam\s)?(?<bas>\d{{2}}:\d{{2}})(?:\s?[-–]\s?(?<bit>\d{{2}}:\d{{2}}))?(?:\sarası)?(?:\s(?:saati\s)?(?<fiyat>{Fiyat}))?$", RegexOptions.IgnoreCase)]
    private static partial Regex SaatDeseni();

    [GeneratedRegex(@",\s+|;\s*|\sve\s")]
    private static partial Regex Ayirac();

    public static List<CevapSatiri> Ayir(string metin)
    {
        var satirlar = new List<CevapSatiri>();
        foreach (var ham in metin.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var madde = ham.StartsWith("• ");
            var yazi = madde ? ham[2..].Trim() : ham;
            var iki = madde ? yazi.IndexOf(": ", StringComparison.Ordinal) : -1;
            var baslik = iki > 0 ? yazi[..iki] : "";
            var kalan = iki > 0 ? yazi[(iki + 2)..].Trim() : yazi;
            var saatler = madde ? SaatleriOku(kalan) : [];
            // Alt alta yazılmış yalnız saatler tek sırada gösterilir.
            if (saatler.Count > 0 && baslik == "" && satirlar.LastOrDefault() is { Baslik: "", Saatler.Count: > 0 } onceki)
                satirlar[^1] = onceki with { Saatler = [.. onceki.Saatler, .. saatler] };
            else satirlar.Add(new CevapSatiri(madde, baslik, saatler.Count > 0 ? "" : kalan, saatler));
        }
        return satirlar;
    }

    /// <summary>Yazının tamamı saatlerden oluşmuyorsa boş döner. "09:00-11:00, 12:00-18:00 saati 1.300 ₺" yazımında fiyat iki aralığa da aittir.</summary>
    private static List<CevapSaati> SaatleriOku(string yazi)
    {
        var saatler = new List<CevapSaati>();
        foreach (var parca in Ayirac().Split(yazi.TrimEnd('.', ' ')).Reverse())
        {
            var m = SaatDeseni().Match(parca.Trim());
            var fiyat = m.Groups["fiyat"].Value;
            if (!m.Success || !m.Groups["bit"].Success && fiyat == "") return [];
            if (fiyat == "" && saatler.Count > 0) fiyat = saatler[0].Fiyat;
            var on = m.Groups["on"].Value;
            saatler.Insert(0, new CevapSaati((on == "" ? "" : char.ToUpper(on[0]) + on[1..]) + m.Groups["bas"].Value +
                                             (m.Groups["bit"].Success ? " – " + m.Groups["bit"].Value : ""), fiyat));
        }
        // Fiyat başta yazılıp sonda eksik kaldıysa hangi saate ait olduğu belli değildir.
        return saatler.Any(x => x.Fiyat != "") && saatler.Any(x => x.Fiyat == "") ? [] : saatler;
    }
}
