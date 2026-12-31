namespace HaliSaha.UI.Controls;

/// <summary>
/// İçindeki kartı içeriği kadar, yanındaki kart daha uzunsa onun kadar yükseltir; kalan yer sayfada boş durur.
/// İçerik alana sığmazsa kart alanla sınırlanır ve kendi içinde kayar.
/// </summary>
public class SiganAlan : Panel, IBoyuUyan
{
    private readonly Kart _kart;
    private readonly Func<int> _icerikBoyu;
    private int _uzatma, _sonDogal;

    public event Action? DogalBoyDegisti;

    public SiganAlan(Kart kart, Func<int> icerikBoyu)
    {
        _kart = kart;
        _icerikBoyu = icerikBoyu;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        kart.Dock = DockStyle.Top;
        Controls.Add(kart);
    }

    public int DogalBoy => _kart.CerceveBoyu + _icerikBoyu();

    public void Uzat(int boy)
    {
        _uzatma = boy;
        Yerlestir();
    }

    /// <summary>İçerik değişince çağrılır.</summary>
    public void Yenile()
    {
        Yerlestir();
        if (DogalBoy == _sonDogal) return;
        _sonDogal = DogalBoy;
        DogalBoyDegisti?.Invoke();
    }

    private void Yerlestir()
    {
        if (ClientSize.Height > 0) _kart.Height = Math.Min(ClientSize.Height, Math.Max(DogalBoy, _uzatma));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Yenile();
    }
}
