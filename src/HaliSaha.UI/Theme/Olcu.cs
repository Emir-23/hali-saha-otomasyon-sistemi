namespace HaliSaha.UI.Theme;

/// <summary>
/// Ekran ölçeğine göre boyut. Kodda ölçüler %100 ölçek için yazılır; %125 ekranda 100.Px() = 125 olur.
/// </summary>
public static class Olcu
{
    private static readonly Lazy<float> Oran = new(() =>
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96f;
    });

    public static int Px(this int deger) => (int)Math.Round(deger * Oran.Value);
    public static float Px(this float deger) => deger * Oran.Value;
}
