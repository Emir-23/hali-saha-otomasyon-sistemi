using HaliSaha.Business.Models;

namespace HaliSaha.Business.Interfaces;

public interface ISohbetService
{
    /// <summary>Son mesajdaki soruyu, önceki konuşmayı da dikkate alarak cevaplar.</summary>
    Task<string> CevaplaAsync(IReadOnlyList<SohbetMesaji> mesajlar);
}
