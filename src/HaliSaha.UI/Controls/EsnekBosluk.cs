using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Kart komşusuna uyup uzayınca artan yeri alan boşluk. Düğmenin üstüne konursa düğme kartın dibinde kalır.</summary>
public class EsnekBosluk : Panel
{
    private readonly int _temel;

    public EsnekBosluk(int boy)
    {
        _temel = boy.Px();
        Dock = DockStyle.Top;
        Height = _temel;
    }

    public int Ek => Height - _temel;

    public void Esnet(int ek) => Height = _temel + Math.Max(0, ek);
}
