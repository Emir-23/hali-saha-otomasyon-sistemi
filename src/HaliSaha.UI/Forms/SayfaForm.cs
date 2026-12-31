using System.ComponentModel;
using System.Runtime.CompilerServices;
using DevExpress.XtraEditors;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>Kabuk içinde açılan bütün ekranların ortak temeli.</summary>
public abstract class SayfaForm : XtraForm
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KabukForm? Kabuk { get; set; }

    /// <summary>Başka ekrandan gelen seçim, ör. ödemesi alınacak rezervasyonun numarası.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Parametre { get; set; }

    private KaydirmaliPanel? _kaydirma;
    private int _enAzBoy;

    protected SayfaForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        Tema.FormuHazirla(this);
        Tema.AcikGorunum(LookAndFeel);
        Padding = new Padding(34.Px(), 6.Px(), 34.Px(), 26.Px()); // Kart gölgesiyle birlikte kenar boşluğu 40 olur
    }

    /// <summary>Pencere bundan alçaksa kartlar ezilmek yerine sayfa kaydırılır (%100 ölçekte piksel). İçerik eklendikten sonra çağrılır.</summary>
    /// <param name="olculmus">Ekranda ölçülmüş, yeniden ölçeklenmeyecek ek yükseklik.</param>
    protected void EnAzBoy(int boy, int olculmus = 0)
    {
        _enAzBoy = boy.Px() + olculmus;
        if (_kaydirma is null)
        {
            var icerik = Controls[0];
            _kaydirma = new KaydirmaliPanel();
            icerik.Dock = DockStyle.None;
            _kaydirma.Controls.Add(icerik);
            _kaydirma.ClientSizeChanged += (_, _) => IcerigiYerlestir();
            Controls.Add(_kaydirma);
        }
        _kaydirma.AutoScrollMinSize = new Size(0, _enAzBoy);
        IcerigiYerlestir();
    }

    private void IcerigiYerlestir()
    {
        var (alan, tasar) = (_kaydirma!.ClientSize, _kaydirma.ClientSize.Height < _enAzBoy);
        _kaydirma.Controls[0].Bounds = new Rectangle(0, _kaydirma.AutoScrollPosition.Y, alan.Width - (tasar ? 14.Px() : 0), Math.Max(alan.Height, _enAzBoy));
    }

    /// <summary>Yeni açılan halı sahanın henüz sahası yokken sayfanın yerine ilk adımı gösterir.</summary>
    protected void IlkSahayiEklet()
    {
        foreach (Control c in Controls) c.Visible = false;
        var dugme = UiChrome.Dugme("İlk Sahayı Ekle", DugmeTuru.Ana, () => Git("saha"), Simge.Arti);
        dugme.Height = 50.Px();
        var kart = new Kart().Diz(
            UiChrome.Yazi("Önce sahanızı ekleyin", 15f, boy: 40, kalin: true),
            UiChrome.Yazi("Sahanın adını, saatlik ücretini ve çalışma saatlerini yazın. Ardından rezervasyon alabilirsiniz.", 11f, Tema.OnCardMuted, 58),
            UiChrome.Bosluk(8), dugme);
        kart.Dock = DockStyle.None;
        kart.Location = new Point(Padding.Left, Padding.Top);
        kart.MinimumSize = new Size(560.Px(), 0);
        kart.MaximumSize = new Size(560.Px(), 0);
        Controls.Add(kart);
    }

    protected void Git(string sayfa, object? parametre = null) => Kabuk?.Navigate(sayfa, parametre);

    /// <summary>Üstteki sayfa adını içeriğe göre değiştirir, ör. "Bugün 5 maç var".</summary>
    protected void Baslik(string baslik, string aciklama)
    {
        if (Acik) Kabuk?.BaslikYaz(baslik, aciklama);
    }

    /// <summary>Veriler yüklenirken başka sayfaya geçildiyse false olur; üst bölüm artık o sayfanındır.</summary>
    private bool Acik => Parent is not null;

    /// <summary>Sayfanın ana düğmesini üst bölüme, sayfa adının karşısına koyar.</summary>
    protected void Ustte(Control dugme)
    {
        if (Acik) Kabuk?.UsteKoy(dugme);
    }

    protected void Bildir(string mesaj) => Kabuk?.Bildir(mesaj);

    protected static Task Calistir(Func<Task> islem, Control? mesgul = null, [CallerFilePath] string ekran = "") =>
        UiHelpers.GuvenliCalistirAsync(islem, mesgul, ekran);
}
