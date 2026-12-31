namespace HaliSaha.UI.Controls;

/// <summary>Yan yana dizilince alt kenarı komşusuyla hizalanabilen parça. Hizalamayı <see cref="Helpers.UiChrome.Yan"/> yapar.</summary>
public interface IBoyuUyan
{
    /// <summary>İçeriğin kendi yüksekliği; uzatma payı sayılmaz.</summary>
    int DogalBoy { get; }

    /// <summary>Parçayı verilen yüksekliğe uzatır. İçerik bundan uzunsa bir şey değişmez.</summary>
    void Uzat(int boy);

    event Action? DogalBoyDegisti;
}
