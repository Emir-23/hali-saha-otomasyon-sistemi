using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Kartları yukarıdan aşağıya dizen, sığmazsa kayan sütun. Uzatılınca son kart uzar.</summary>
public class KartSutunu : KaydirmaliPanel, IBoyuUyan
{
    private readonly Kart[] _kartlar;

    public event Action? DogalBoyDegisti;

    public KartSutunu(params Kart[] kartlar)
    {
        _kartlar = kartlar;
        foreach (var k in kartlar)
        {
            if (Controls.Count > 0) { var b = UiChrome.Bosluk(14); Controls.Add(b); b.BringToFront(); }
            Controls.Add(k);
            k.BringToFront();
            k.SizeChanged += (_, _) => DogalBoyDegisti?.Invoke();
        }
    }

    public IReadOnlyList<Kart> Kartlar => _kartlar;

    public int DogalBoy => _kartlar.Sum(k => k.DogalBoy) + (_kartlar.Length - 1) * 14.Px();

    public void Uzat(int boy) => _kartlar[^1].Esnet(_kartlar[^1].DogalBoy + boy - DogalBoy);
}
