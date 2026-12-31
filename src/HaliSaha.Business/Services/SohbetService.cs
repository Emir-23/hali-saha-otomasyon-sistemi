using System.Globalization;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;

namespace HaliSaha.Business.Services;

/// <summary>
/// Yapay zekâ sohbetlerinin ortak akışı: kurallar, güncel veri ve önceki konuşma birlikte Gemini'ye sorulur.
/// Neyin gönderileceğine türeyen sınıf karar verir. Yalnızca okur, kayıt değiştirmez.
/// </summary>
public abstract class SohbetService(IGeminiAiService gemini) : ISohbetService
{
    private const int HatirlananSoru = 6;
    protected static readonly CultureInfo Tr = new("tr-TR");

    private const string OrtakKurallar = """
        - Türkçe, kısa ve sade yaz, "siz" diye hitap et; önce sorunun cevabını ver.
        - Yalnızca aşağıdaki veriye dayan, sayı uydurma. Verinin büyük harfli bölüm adlarını cevaba yazma.
        - Halı sahayla ilgisi olmayan sorularda tek cümleyle konuya dön.
        - Düz yazı kullan. Liste gerekirse satırlar "- " ile başlasın; ** ve # gibi biçim işaretleri kullanma.
        """;

    /// <summary>Asistanın kime yardım ettiği ve o role özel kurallar.</summary>
    protected abstract string Kurallar { get; }

    /// <summary>Soruyla birlikte gönderilen güncel bilgiler.</summary>
    protected abstract Task<string> VeriAsync(DateTime simdi);

    /// <summary>API anahtarı yokken gösterilen, yapay zekâsız özet.</summary>
    protected abstract Task<string> HazirOzetAsync();

    public async Task<string> CevaplaAsync(IReadOnlyList<SohbetMesaji> mesajlar)
    {
        if (!gemini.YapilandirilmisMi) return await HazirOzetAsync();
        return Sadelestir(await gemini.YanitUretAsync($"{Kurallar}\n{OrtakKurallar}\n\n{await VeriAsync(DateTime.Now)}", Gecmis(mesajlar)));
    }

    /// <summary>Cevaplanmış son sorular ve yeni soru. Cevabı alınamayan sorular atlanır.</summary>
    private static List<SohbetMesaji> Gecmis(IReadOnlyList<SohbetMesaji> mesajlar)
    {
        var ciftler = Enumerable.Range(0, mesajlar.Count - 1)
            .Where(i => mesajlar[i].Kullanicidan && mesajlar[i + 1] is { Kullanicidan: false, Hata: false })
            .TakeLast(HatirlananSoru)
            .SelectMany(i => new[] { mesajlar[i], mesajlar[i + 1] });
        return [.. ciftler, mesajlar[^1]];
    }

    /// <summary>Art arda gelen saatleri birleştirir: "09:00-17:00, 21:00-23:00".</summary>
    /// <param name="ek">Saatin yanına yazılacak bilgi, ör. fiyat. Bilgisi farklı saatler birleştirilmez.</param>
    protected static string Araliklar(IEnumerable<SaatSlotu> slotlar, Func<SaatSlotu, string>? ek = null)
    {
        var araliklar = new List<(TimeSpan Bas, TimeSpan Bit, string Ek)>();
        foreach (var s in slotlar)
        {
            var bilgi = ek?.Invoke(s) ?? "";
            if (araliklar.Count > 0 && araliklar[^1].Bit == s.Baslangic && araliklar[^1].Ek == bilgi) araliklar[^1] = (araliklar[^1].Bas, s.Bitis, bilgi);
            else araliklar.Add((s.Baslangic, s.Bitis, bilgi));
        }
        return araliklar.Count == 0 ? "yok" : string.Join(", ", araliklar.Select(x => $"{Saat(x.Bas)}-{Saat(x.Bit)}{x.Ek}"));
    }

    /// <summary>Model yine de biçim işareti kullanırsa temizler; balonda düz yazı görünür.</summary>
    private static string Sadelestir(string metin) => string.Join('\n', metin.Replace("**", "").Split('\n')
        .Select(x => x.TrimEnd())
        .Select(x => x.TrimStart() is ['-' or '*' or '•', ' ', ..] y ? "• " + y[2..].TrimStart() : x.TrimStart('#', ' ')));

    protected static string Para(decimal tutar) => tutar.ToString(tutar % 1 == 0 ? "N0" : "N2", Tr) + " ₺";
    protected static string Saat(TimeSpan saat) => $"{(int)saat.TotalHours:00}:{saat.Minutes:00}";
}
