using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Eşit boyutlu kartları bulunduğu genişliğe göre sütunlara böler, sığmazsa kayar.</summary>
public class KartDizisi : KaydirmaliPanel, IBoyuUyan
{
    private readonly int _enAz, _enCok, _boy, _bosluk;
    private readonly float _enCokEsneme;
    private int _uzatma;

    /// <param name="enCokEsneme">Kartların, yanındaki karta uymak için en çok kaç katına uzayabileceği. Bu da yetmezse hiç uzamazlar.</param>
    public KartDizisi(int enAz, int enCok, int boy, int bosluk = 16, float enCokEsneme = 1f)
    {
        _enCokEsneme = enCokEsneme;
        (_enAz, _enCok, _boy, _bosluk) = (enAz.Px(), enCok.Px(), boy.Px(), bosluk.Px());
    }

    public int IcerikBoyu { get; private set; }

    public event Action? BoyDegisti;

    public int DogalBoy => IcerikBoyu;

    public event Action? DogalBoyDegisti { add => BoyDegisti += value; remove => BoyDegisti -= value; }

    public void Uzat(int boy)
    {
        if (_uzatma == boy || _enCokEsneme <= 1) return;
        _uzatma = boy;
        Yerlestir();
    }

    /// <summary>Verilen sayıda kartın şu anki genişlikte kaplayacağı yükseklik.</summary>
    public int BoyHesapla(int adet) => adet == 0 ? 0 : ((adet - 1) / SutunSayisi(adet) + 1) * (_boy + _bosluk) - _bosluk;

    // Az sayıda kartta son satırda tek kart kalmasın: mümkünse satırlar eşit dolsun (6 kart 5+1 yerine 3+3).
    private int SutunSayisi(int adet)
    {
        var sigan = Math.Max(1, (ClientSize.Width + _bosluk) / (_enAz + _bosluk));
        return adet > 9 ? sigan : Enumerable.Range(1, sigan).Reverse().FirstOrDefault(s => s >= Math.Min(2, sigan) && s >= (sigan + 1) / 2 && adet % s == 0, sigan);
    }

    public void Goster(IEnumerable<Control> kartlar)
    {
        SuspendLayout();
        foreach (var eski in Controls.Cast<Control>().ToList()) eski.Dispose();
        Controls.AddRange(kartlar.ToArray());
        ResumeLayout();
        Yerlestir();
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        Yerlestir();
    }

    private void Yerlestir()
    {
        if (Controls.Count == 0 || ClientSize.Width < 50) return;
        var bosluk = _bosluk;
        var sutun = SutunSayisi(Controls.Count);
        var en = Math.Min(_enCok, (ClientSize.Width - (sutun - 1) * bosluk) / sutun);
        if (Controls.Count < sutun) en = Math.Min(_enCok, (ClientSize.Width - (Controls.Count - 1) * bosluk) / Controls.Count);
        var toplam = BoyHesapla(Controls.Count);
        var satir = (Controls.Count - 1) / sutun + 1;
        var uzun = (_uzatma + bosluk) / satir - bosluk;
        var boy = uzun > _boy && uzun <= _boy * _enCokEsneme ? uzun : _boy;
        for (var i = 0; i < Controls.Count; i++)
            Controls[i].Bounds = new Rectangle(i % sutun * (en + bosluk), i / sutun * (boy + bosluk) + AutoScrollPosition.Y, en, boy);
        AutoScrollMinSize = new Size(0, satir * (boy + bosluk) - bosluk);
        if (toplam == IcerikBoyu) return;
        IcerikBoyu = toplam;
        BoyDegisti?.Invoke();
    }
}
