using System.Drawing.Drawing2D;
using DevExpress.Utils.Drawing;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

public sealed record Sayfa(string Anahtar, string Baslik, string Aciklama, string Simge, Type Form);

/// <summary>
/// Giriş yapınca açılan ana pencere: solda menü, üstte sayfa adı ve kullanıcı, ortada açık sayfa.
/// Süper admin, halı saha sahibi ve müşteri pencereleri bundan türer; yalnızca menüleri farklıdır.
/// </summary>
public abstract class KabukForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly Panel _icerik = new() { Dock = DockStyle.Fill, BackColor = Tema.Surface };
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Fill };
    private readonly Etiket _baslik = UiChrome.Yazi("", 26f, Tema.OnSurface, 60, kalin: true);
    private readonly Etiket _aciklama = UiChrome.Yazi("", 11.5f, Tema.OnSurfaceMuted, 26);
    private readonly Panel _sayfaDugmesi = new() { Dock = DockStyle.Right, Width = 0, Padding = new Padding(0, 10.Px(), 26.Px(), 0) };
    private readonly Dictionary<string, (Sayfa Sayfa, AccordionControlElement Oge)> _sayfalar = [];
    private readonly Kart _bildirim = new() { Dock = DockStyle.None, Visible = false, BackColor = Tema.Primary };
    private readonly Etiket _bildirimYazi = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = Tema.FontKalin(11f) };
    private readonly Etiket _isletmeAdi;
    private readonly System.Windows.Forms.Timer _bildirimSure = new() { Interval = 3500 };

    /// <param name="isletme">Menünün üstünde, uygulama adının altında görünen yazı.</param>
    protected KabukForm(IServiceProvider services, string kullanici, string rol, string isletme, params (string? Grup, Sayfa[] Sayfalar)[] menu)
    {
        _services = services;
        _isletmeAdi = UiChrome.Yazi(isletme, renk: Tema.MenuSoluk, boy: 18);
        _isletmeAdi.Font = new Font("Segoe UI", 8.5f);
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1280.Px(), 680.Px());
        Tema.FormuHazirla(this);
        Tema.KoyuCerceve(LookAndFeel); // Pencere çubuğu menüyle aynı renkte
        Tema.AcikGorunum(_menu.LookAndFeel);

        _bildirim.Padding = new Padding(28.Px(), 0, 28.Px(), 4.Px());
        _bildirim.Controls.Add(_bildirimYazi);
        _bildirimSure.Tick += (_, _) => { _bildirimSure.Stop(); _bildirim.Hide(); };

        Controls.Add(_bildirim);
        Controls.Add(_icerik);
        Controls.Add(Ust(kullanici, rol));
        Controls.Add(Yan(menu));
        Shown += (_, _) => Navigate(menu[0].Sayfalar[0].Anahtar);
    }

    public void Navigate(string anahtar, object? parametre = null)
    {
        if (!_sayfalar.TryGetValue(anahtar, out var hedef)) return;
        var (sayfa, oge) = hedef;
        Text = $"Halı Saha Otomasyon Sistemi – {sayfa.Baslik}";
        BaslikYaz(sayfa.Baslik, sayfa.Aciklama);
        UsteKoy(null);
        _menu.SelectedElement = oge;

        var form = (SayfaForm)_services.GetRequiredService(sayfa.Form);
        form.Kabuk = this;
        form.Parametre = parametre;
        form.TopLevel = false;
        form.Dock = DockStyle.Fill;
        ActiveControl = _menu; // Eski sayfa kapanınca odak "Çıkış Yap" düğmesine kaymasın
        _icerik.SuspendLayout();
        _icerik.Controls.Clear();
        _icerik.Controls.Add(form);
        form.Show();
        _icerik.ResumeLayout();
    }

    public Sayfa SayfaGetir(string anahtar) => _sayfalar[anahtar].Sayfa;

    /// <summary>Yazıda "Kasa sayfası" biçiminde adı geçen menü sayfaları.</summary>
    public IEnumerable<Sayfa> GecenSayfalar(string metin) => _sayfalar.Values.Select(x => x.Sayfa).Where(x => metin.Contains(x.Baslik + " sayfa"));

    public void BaslikYaz(string baslik, string aciklama) => (_baslik.Text, _aciklama.Text) = (baslik, aciklama);

    public void IsletmeAdiYaz(string ad) => _isletmeAdi.Text = ad;

    /// <summary>Açık sayfanın ana düğmesi; sayfa değişince kaldırılır.</summary>
    public void UsteKoy(Control? dugme)
    {
        foreach (var eski in _sayfaDugmesi.Controls.Cast<Control>().ToList()) eski.Dispose();
        _sayfaDugmesi.Width = dugme is null ? 0 : dugme.Width + _sayfaDugmesi.Padding.Right;
        if (dugme is null) return;
        dugme.Height = 52.Px();
        dugme.Dock = DockStyle.Top;
        _sayfaDugmesi.Controls.Add(dugme);
    }

    /// <summary>İşlem sonucunu sağ altta kısa süre gösterir; kullanıcıya "Tamam" dedirtmez.</summary>
    public void Bildir(string mesaj)
    {
        _bildirimYazi.Text = mesaj;
        var en = TextRenderer.MeasureText(mesaj, _bildirimYazi.Font).Width + 72.Px();
        _bildirim.Size = new Size(Math.Min(en, ClientSize.Width / 2), 66.Px());
        _bildirim.Location = new Point(ClientSize.Width - _bildirim.Width - 24.Px(), ClientSize.Height - _bildirim.Height - 24.Px());
        _bildirim.Show();
        _bildirim.BringToFront();
        _bildirimSure.Stop();
        _bildirimSure.Start();
    }

    private Panel Ust(string kullanici, string rol)
    {
        var ust = new Panel { Dock = DockStyle.Top, Height = 118.Px(), BackColor = Tema.Surface, Padding = new Padding(40.Px(), 14.Px(), 40.Px(), 0) };
        var cikis = UiChrome.Dugme("Çıkış Yap", DugmeTuru.Sade, () => { Oturum.Bitir(); Close(); }, Simge.Cikis);
        cikis.Dock = DockStyle.Top;
        var sag = new Panel { Dock = DockStyle.Right, Width = cikis.Width, Padding = new Padding(0, 13.Px(), 0, 0) };
        sag.Controls.Add(cikis);

        var kim = new Panel { Dock = DockStyle.Right, Padding = new Padding(12.Px(), 13.Px(), 0, 0) };
        var gorev = UiChrome.Yazi(rol, 10f, Tema.OnSurfaceMuted, 22);
        kim.Controls.Add(gorev);
        var ad = UiChrome.Yazi(kullanici, 11f, Tema.OnSurface, 24);
        ad.Font = Tema.FontKalin(11f);
        kim.Controls.Add(ad);
        var yaziEni = Math.Max(TextRenderer.MeasureText(kullanici, ad.Font).Width, TextRenderer.MeasureText(rol, gorev.Font).Width);
        kim.Width = Math.Min(260.Px(), yaziEni + 34.Px());
        var avatar = new PictureBox
        {
            Dock = DockStyle.Right, Width = 48.Px(), SizeMode = PictureBoxSizeMode.Normal, Padding = new Padding(0, 12.Px(), 0, 0),
            Image = Resim(48, (g, r) => Simge.Avatar(g, kullanici, r))
        };
        var sol = new Panel { Dock = DockStyle.Fill };
        sol.Controls.Add(_aciklama);
        sol.Controls.Add(_baslik);
        ust.Controls.Add(sol);
        ust.Controls.Add(_sayfaDugmesi);
        ust.Controls.Add(avatar);
        ust.Controls.Add(kim);
        ust.Controls.Add(sag);
        return ust;
    }

    private static Bitmap Resim(int boyut, Action<Graphics, Rectangle> ciz)
    {
        var resim = new Bitmap(boyut.Px(), boyut.Px());
        using var g = Graphics.FromImage(resim);
        ciz(g, new Rectangle(0, 0, resim.Width - 1, resim.Height - 1));
        return resim;
    }

    private Panel Yan((string? Grup, Sayfa[] Sayfalar)[] menu)
    {
        var yan = new Panel { Dock = DockStyle.Left, Width = 236.Px(), BackColor = Tema.MenuZemin, Padding = new Padding(8.Px(), 0, 8.Px(), 0) };

        _menu.ViewType = AccordionControlViewType.Standard;
        _menu.ShowFilterControl = ShowFilterControl.Never;
        _menu.AllowItemSelection = true;
        _menu.ExpandElementMode = ExpandElementMode.Multiple;
        _menu.OptionsMinimizing.AllowMinimizing = false;
        _menu.ScrollBarMode = ScrollBarMode.Touch;
        _menu.ItemHeight = 38; // Bileşen bu iki değeri ekran ölçeğine göre kendisi büyütür
        _menu.GroupHeight = 36;
        _menu.Appearance.AccordionControl.BackColor = Tema.MenuZemin;
        _menu.Appearance.AccordionControl.Options.UseBackColor = true;
        _menu.BackColor = Tema.MenuZemin;
        _menu.CustomDrawElement += MenuCiz;
        _menu.ElementClick += (_, e) =>
        {
            if (e.Element.Tag is string anahtar) Navigate(anahtar);
        };

        foreach (var (grup, sayfalar) in menu)
        {
            var ogeler = sayfalar.Select(s =>
            {
                var oge = new AccordionControlElement { Text = s.Baslik, Style = ElementStyle.Item, Tag = s.Anahtar };
                oge.ImageOptions.Image = Simge.Ciz(s.Simge, 18, Tema.MenuSimge);
                _sayfalar[s.Anahtar] = (s, oge);
                return oge;
            }).ToArray();
            if (grup is null)
            {
                _menu.Elements.AddRange(ogeler);
                continue;
            }
            var baslik = new AccordionControlElement { Text = grup, Style = ElementStyle.Group, Expanded = true };
            baslik.Elements.AddRange(ogeler);
            _menu.Elements.Add(baslik);
        }

        var marka = new Panel { Dock = DockStyle.Top, Height = 72.Px(), Padding = new Padding(10.Px(), 15.Px(), 0, 0) };
        var adlar = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10.Px(), 0, 0, 0) };
        var uygulama = UiChrome.Yazi("Halı Saha", renk: Tema.MenuYazi, boy: 24);
        uygulama.Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold);
        adlar.Controls.Add(_isletmeAdi);
        adlar.Controls.Add(uygulama);
        marka.Controls.Add(adlar);
        marka.Controls.Add(new PictureBox { Dock = DockStyle.Left, Width = 40.Px(), SizeMode = PictureBoxSizeMode.Normal, Image = new Bitmap(new Icon(Tema.Logo, 256, 256).ToBitmap(), 40.Px(), 40.Px()) });
        yan.Controls.Add(_menu);
        yan.Controls.Add(marka);
        return yan;
    }

    /// <summary>Menü satırları temanın koyu renkleriyle çizilir; yerleşim ve tıklama DevExpress menüsünündür.</summary>
    private void MenuCiz(object sender, CustomDrawElementEventArgs e)
    {
        e.Handled = true;
        var (g, bilgi, satir) = (e.Graphics, e.ObjectInfo, e.ObjectInfo.HeaderBounds);
        const TextFormatFlags bicim = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        using (var zemin = new SolidBrush(Tema.MenuZemin)) g.FillRectangle(zemin, satir);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (e.Element.Style == ElementStyle.Group)
        {
            TextRenderer.DrawText(g, bilgi.Text, Tema.FontMenu(9f), satir with { X = bilgi.TextBounds.X }, Tema.MenuSoluk, bicim);
            var ok = bilgi.ExpandCollapseButtonBounds;
            var (x, y, yon) = (ok.X + ok.Width / 2f, ok.Y + ok.Height / 2f, e.Element.Expanded ? 1 : -1);
            using var kalem = new Pen(Color.FromArgb(0xF0, 0xF0, 0xF0), 1.5f.Px());
            g.DrawLines(kalem, [new PointF(x - 5f.Px(), y + yon * 2.5f.Px()), new PointF(x, y - yon * 2.5f.Px()), new PointF(x + 5f.Px(), y + yon * 2.5f.Px())]);
            return;
        }

        var secili = _menu.SelectedElement == e.Element;
        if (secili || bilgi.State.HasFlag(ObjectState.Hot))
        {
            using var yol = Simge.Yuvarlak(satir, 3.Px());
            using var firca = new SolidBrush(secili ? Tema.MenuSecili : Tema.MenuUzerinde);
            g.FillPath(firca, yol);
        }
        if (secili)
        {
            using var firca = new SolidBrush(Tema.MenuSimge);
            g.FillRectangle(firca, satir.X, satir.Y + 6.Px(), 2.5f.Px(), satir.Height - 12.Px());
        }
        if (bilgi.Image is { } simge) g.DrawImage(simge, bilgi.ImageBounds with { Y = bilgi.ImageBounds.Y + 1 });
        TextRenderer.DrawText(g, bilgi.Text, Tema.FontMenu(10.8f), satir with { X = bilgi.TextBounds.X, Width = satir.Right - bilgi.TextBounds.X, Y = satir.Y + 2 }, Tema.MenuYazi, bicim);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _bildirimSure.Dispose();
        base.Dispose(disposing);
    }
}
