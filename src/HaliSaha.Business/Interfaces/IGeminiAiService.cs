using HaliSaha.Business.Models;

namespace HaliSaha.Business.Interfaces;

public interface IGeminiAiService
{
    Task<string> YanitUretAsync(string sistemBaglami, IReadOnlyList<SohbetMesaji> mesajlar);
    bool YapilandirilmisMi { get; }
}
