using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace HaliSaha.UI.Helpers;

public sealed class SistemAyarlari
{
    public string TesisAdi { get; set; } = "Merkez Halı Saha Tesisleri";
    public string ParaBirimi { get; set; } = "TRY (₺)";
    public string Yogunluk { get; set; } = "Rahat";
    public string? SonYedekZamani { get; set; }
}

public static class SistemAyarlariStore
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private static string DosyaYolu => Path.Combine(AppContext.BaseDirectory, "sistem-ayarlari.json");
    public static string GeminiKeyDosyaYolu => Path.Combine(AppContext.BaseDirectory, "gemini-key.local.txt");

    public static SistemAyarlari Yukle()
    {
        try
        {
            if (!File.Exists(DosyaYolu)) return new SistemAyarlari();
            var json = File.ReadAllText(DosyaYolu);
            return JsonSerializer.Deserialize<SistemAyarlari>(json) ?? new SistemAyarlari();
        }
        catch
        {
            return new SistemAyarlari();
        }
    }

    public static void Kaydet(SistemAyarlari ayar) =>
        File.WriteAllText(DosyaYolu, JsonSerializer.Serialize(ayar, JsonOpts));

    public static string? GeminiAnahtariOku(IConfiguration configuration)
    {
        try
        {
            if (File.Exists(GeminiKeyDosyaYolu))
            {
                var key = File.ReadAllText(GeminiKeyDosyaYolu).Trim();
                if (!string.IsNullOrWhiteSpace(key) && !key.Contains("BURAYA", StringComparison.OrdinalIgnoreCase))
                    return key;
            }
        }
        catch { /* ignore */ }

        var cfg = configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(cfg) || cfg.Contains("BURAYA", StringComparison.OrdinalIgnoreCase))
            return null;
        return cfg;
    }

    public static void GeminiAnahtariYaz(string apiKey) =>
        File.WriteAllText(GeminiKeyDosyaYolu, apiKey.Trim());

    public static string Maskele(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "Tanımlı değil";
        if (key.Length <= 10) return new string('•', key.Length);
        return key[..6] + new string('•', Math.Max(8, key.Length - 10)) + key[^4..];
    }
}
