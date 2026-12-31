using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Models;

namespace HaliSaha.UI.Helpers;

/// <summary>Açık oturumun yapay zekâ sohbeti. Başka sayfaya geçince kaybolmaz, çıkış yapınca silinir.</summary>
public sealed class Sohbet
{
    private readonly List<SohbetMesaji> _mesajlar = [];

    public IReadOnlyList<SohbetMesaji> Mesajlar => _mesajlar;
    public bool Bekliyor { get; private set; }
    public event Action? Degisti;

    /// <summary>Soruyu ekler ve cevabı bekler. Cevap alınamazsa nedeni sohbete yazılır ve false döner.</summary>
    public async Task<bool> SorAsync(string soru, ISohbetService servis)
    {
        if (Bekliyor) return false;
        Bekliyor = true;
        _mesajlar.Add(new SohbetMesaji(true, soru));
        Degisti?.Invoke();
        SohbetMesaji cevap;
        try
        {
            cevap = new SohbetMesaji(false, await servis.CevaplaAsync(_mesajlar));
        }
        catch (Exception ex)
        {
            cevap = new SohbetMesaji(false, ex is BusinessException ? ex.Message : "Beklenmeyen bir hata oluştu: " + ex.Message, Hata: true);
        }
        _mesajlar.Add(cevap);
        Bekliyor = false;
        Degisti?.Invoke();
        return !cevap.Hata;
    }

    public void Temizle()
    {
        if (Bekliyor) return;
        _mesajlar.Clear();
        Degisti?.Invoke();
    }
}
