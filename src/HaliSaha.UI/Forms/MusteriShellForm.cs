using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

/// <summary>Müşteri portalı kabuğu — Accordion menü (C2–C6).</summary>
public class MusteriShellForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
    private readonly AccordionControl _nav = new();
    private readonly LabelControl _baslik = new();
    private readonly Dictionary<string, AccordionControlElement> _ogeler = new();

    public MusteriShellForm(IServiceProvider services)
    {
        _services = services;
        Text = "HaliSaha — Oyuncu Portalı";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 720);
        NightPitchTheme.ApplyDarkForm(this);

        Controls.Add(_content);
        Controls.Add(BuildSidebar());
        Controls.Add(BuildHeader());
        Controls.Add(BuildFooter());

        Shown += (_, _) => Navigate("ana");
    }

    public void Navigate(string key)
    {
        switch (key.ToLowerInvariant())
        {
            case "ana":
                Ac<MusteriAnaSayfaForm>("Ana Sayfa", "ana");
                break;
            case "rezerve":
                Ac<MusteriRezerveForm>("Saha Rezerve Et", "rezerve");
                break;
            case "rezervasyonlarim":
                Ac<MusteriRezervasyonlarimForm>("Rezervasyonlarım", "rezervasyonlarim");
                break;
            case "siparis":
                Ac<MusteriSiparisForm>("Ekstra Sipariş", "siparis");
                break;
            case "profil":
                Ac<MusteriProfilForm>("Profilim", "profil");
                break;
        }
    }

    private void Ac<T>(string baslik, string navKey) where T : Form
    {
        Text = $"HaliSaha — {baslik}";
        _baslik.Text = baslik;
        if (_ogeler.TryGetValue(navKey, out var item))
            _nav.SelectedElement = item;
        var form = _services.GetRequiredService<T>();
        FormHost.ShowIn(_content, form);
    }

    private Control BuildHeader()
    {
        var header = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 64,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(16, 10, 16, 10)
        };
        header.Appearance.BackColor = NightPitchTheme.SurfacePanel;
        header.Appearance.Options.UseBackColor = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = NightPitchTheme.SurfacePanel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

        var left = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = NightPitchTheme.SurfacePanel
        };
        left.Controls.Add(new Panel
        {
            Size = new Size(36, 36),
            BackColor = NightPitchTheme.Primary,
            Margin = new Padding(0, 4, 12, 0)
        });
        var titles = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = NightPitchTheme.SurfacePanel
        };
        titles.Controls.Add(new Label
        {
            Text = "HaliSaha",
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            BackColor = NightPitchTheme.SurfacePanel
        });
        _baslik.Text = "Oyuncu Portalı";
        _baslik.Appearance.Font = NightPitchTheme.FontBody(9f);
        _baslik.Appearance.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _baslik.Appearance.Options.UseFont = true;
        _baslik.Appearance.Options.UseForeColor = true;
        titles.Controls.Add(_baslik);
        left.Controls.Add(titles);

        var mid = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 8, 0),
            BackColor = NightPitchTheme.SurfacePanel
        };
        mid.Controls.Add(new Label
        {
            Text = "  Müşteri  ",
            Font = NightPitchTheme.FontLabel(8.5f),
            BackColor = NightPitchTheme.PrimaryContainer,
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(8, 4, 0, 0)
        });
        mid.Controls.Add(new Label
        {
            Text = Oturum.AktifMusteri?.AdSoyad ?? "Müşteri",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0),
            BackColor = NightPitchTheme.SurfacePanel
        });

        var btnCikis = new SimpleButton { Text = "Çıkış", Dock = DockStyle.Fill };
        NightPitchTheme.StyleGhostButton(btnCikis);
        btnCikis.Click += (_, _) =>
        {
            Oturum.Bitir();
            Close();
        };

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(mid, 1, 0);
        layout.Controls.Add(btnCikis, 2, 0);
        header.Controls.Add(layout);
        return header;
    }

    private Control BuildSidebar()
    {
        _nav.Dock = DockStyle.Left;
        _nav.Width = 248;
        _nav.ShowFilterControl = ShowFilterControl.Never;
        _nav.AllowItemSelection = true;
        _nav.OptionsMinimizing.AllowMinimizing = true;
        _nav.OptionsMinimizing.NormalWidth = 248;
        _nav.ElementClick += (_, e) =>
        {
            if (e.Element.Style != ElementStyle.Item) return;
            if (e.Element.Tag is string key)
                Navigate(key);
        };

        var grup = new AccordionControlElement { Text = "Oyuncu", Style = ElementStyle.Group, Expanded = true };
        Ekle(grup, "ana", "Ana Sayfa");
        Ekle(grup, "rezerve", "Saha Rezerve Et");
        Ekle(grup, "rezervasyonlarim", "Rezervasyonlarım");
        Ekle(grup, "siparis", "Ekstra Sipariş");
        Ekle(grup, "profil", "Profilim");
        _nav.Elements.Add(grup);
        return _nav;
    }

    private void Ekle(AccordionControlElement grup, string key, string text)
    {
        var item = new AccordionControlElement { Text = text, Style = ElementStyle.Item, Tag = key };
        grup.Elements.Add(item);
        _ogeler[key] = item;
    }

    private Control BuildFooter()
    {
        var m = Oturum.AktifMusteri;
        var ayar = SistemAyarlariStore.Yukle();
        return UiChrome.BottomBar(
            $"Kullanıcı: {m?.AdSoyad} (Müşteri) • Takım: {m?.TakimAdi ?? "—"} • Şube: {ayar.TesisAdi} — İstanbul",
            $"{DateTime.Now:dd MMM yyyy • HH:mm} • Online Rezervasyon Aktif");
    }
}
