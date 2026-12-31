using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;
using Microsoft.Extensions.Configuration;

namespace HaliSaha.Business.Services;

public class GeminiAiService : IGeminiAiService
{
    // Google "yoğun" (5xx) derse bu aralıklarla yeniden denenir.
    private static readonly TimeSpan[] TekrarAraliklari = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)];

    private readonly HttpClient _http;
    private readonly string? _apiKey;
    private readonly string _model;

    public GeminiAiService(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _apiKey = OkuApiKey(configuration);
        _model = configuration["Gemini:Model"] ?? "gemini-3.5-flash-lite";
    }

    private static string? OkuApiKey(IConfiguration configuration)
    {
        try
        {
            var local = Path.Combine(AppContext.BaseDirectory, "gemini-key.local.txt");
            if (File.Exists(local))
            {
                var key = File.ReadAllText(local).Trim();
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

    public bool YapilandirilmisMi => !string.IsNullOrWhiteSpace(_apiKey) && _apiKey != "BURAYA_API_KEY";

    public async Task<string> YanitUretAsync(string sistemBaglami, IReadOnlyList<SohbetMesaji> mesajlar)
    {
        if (!YapilandirilmisMi)
            throw new InvalidOperationException(
                "Gemini API anahtarı tanımlı değil. User Secrets veya appsettings.Development.json içine Gemini:ApiKey ekleyin.");

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent";

        var payload = new
        {
            system_instruction = new
            {
                parts = new[] { new { text = sistemBaglami } }
            },
            contents = mesajlar.Select(m => new
            {
                role = m.Kullanicidan ? "user" : "model",
                parts = new[] { new { text = m.Metin } }
            }).ToArray(),
            // Üst sınır, modelin düşünme payını da kapsar; düşük olursa yanıt yarım kalır.
            generationConfig = new { maxOutputTokens = 8192 }
        };

        string raw;
        try
        {
            for (var deneme = 0; ; deneme++)
            {
                using var istek = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
                istek.Headers.Add("x-goog-api-key", _apiKey); // Anahtar adres satırında görünmesin
                using var response = await _http.SendAsync(istek);
                raw = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode) break;
                if ((int)response.StatusCode < 500 || deneme >= TekrarAraliklari.Length)
                    throw new BusinessException(HataMetni((int)response.StatusCode, raw));
                await Task.Delay(TekrarAraliklari[deneme]);
            }
        }
        catch (HttpRequestException)
        {
            throw new BusinessException("Gemini'ye ulaşılamadı. İnternet bağlantısını kontrol edin.");
        }
        catch (TaskCanceledException)
        {
            throw new BusinessException("Gemini zamanında yanıt vermedi. Biraz sonra tekrar deneyin.");
        }

        using var doc = JsonDocument.Parse(raw);
        var sb = new StringBuilder();
        if (doc.RootElement.TryGetProperty("candidates", out var candidates))
        {
            foreach (var candidate in candidates.EnumerateArray())
            {
                if (!candidate.TryGetProperty("content", out var content)) continue;
                if (!content.TryGetProperty("parts", out var parts)) continue;
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("thought", out var dusunce) && dusunce.ValueKind == JsonValueKind.True) continue;
                    if (part.TryGetProperty("text", out var text))
                        sb.Append(text.GetString());
                }
            }
        }

        var sonuc = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(sonuc))
            throw new BusinessException("Gemini boş yanıt döndürdü. Tekrar deneyin.");

        return sonuc;
    }

    private string HataMetni(int kod, string yanit) => kod switch
    {
        400 when yanit.Contains("API_KEY_INVALID") => "Gemini API anahtarı geçersiz. Süper admin, Ayarlar ekranından güncelleyebilir.",
        403 when yanit.Contains("CONSUMER_SUSPENDED") => "Google, bu anahtarın bağlı olduğu projeyi askıya almış. Başka bir anahtar gerekiyor.",
        401 or 403 => "Gemini API anahtarının yetkisi yok. Süper admin, Ayarlar ekranından kontrol edebilir.",
        404 => $"Gemini modeli bulunamadı: {_model}. Yapılandırmadaki Gemini:Model değerini güncelleyin.",
        429 => "Gemini kullanım sınırı doldu. Biraz sonra tekrar deneyin.",
        >= 500 => "Gemini şu anda yoğun. Biraz sonra tekrar deneyin.",
        _ => $"Gemini isteği kabul etmedi (kod {kod})."
    };
}
