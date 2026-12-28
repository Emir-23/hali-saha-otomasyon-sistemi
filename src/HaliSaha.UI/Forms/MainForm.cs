using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

public class MainForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = NightPitchTheme.Surface };
    private readonly AccordionControl _nav = new();
    private readonly LabelControl _baslik = new();
    private readonly Dictionary<string, AccordionControlElement> _ogeler = new();

    public MainForm(IServiceProvider services)
    {
        _services = services;
        Text = "HaliSaha Otomasyon Sistemi";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 720);
        NightPitchTheme.ApplyDarkForm(this);

        Controls.Add(_content);
        Controls.Add(BuildSidebar());
        Controls.Add(BuildHeader());
        Controls.Add(BuildFooter());

        Shown += (_, _) => Navigate(Oturum.AdminMi ? "dashboard" : "personel");
    }

    public void Navigate(string key)
    {
        var normalized = key.ToLowerInvariant();
        switch (normalized)
        {
            case "dashboard":
            case "gösterge":
                if (Oturum.AdminMi) Ac<DashboardForm>("Gösterge Paneli", "dashboard");
                else Ac<PersonelDashboardForm>("Ana Panel", "personel");
                break;
            case "personel":
            case "ana":
                Ac<PersonelDashboardForm>("Ana Panel", "personel");
                break;
            case "rezervasyon":
            case "rezervasyonlar":
                if (Oturum.AdminMi) Ac<RezervasyonForm>("Rezervasyonlar", "rezervasyon");
                else Ac<HizliRezervasyonForm>("Rezervasyon", "rezervasyon");
                break;
            case "hizli-rezervasyon":
                Ac<HizliRezervasyonForm>("Hızlı Rezervasyon", "rezervasyon");
                break;
            case "saha":
                Ac<SahaForm>("Saha Yönetimi", "saha");
                break;
            case "satis":
            case "satış":
                Ac<SatisForm>("Ürün Satışı", "satis");
                break;
            case "urun":
            case "stok":
                Ac<UrunForm>("Ürün ve Stok", "urun");
                break;
            case "kasa":
                Ac<KasaForm>("Kasa / Ödemeler", "kasa");
                break;
            case "musteri":
            case "müşteri":
                Ac<MusteriForm>(Oturum.AdminMi ? "Müşteriler" : "Müşteri Hızlı Kayıt", "musteri");
                break;
            case "rapor":
                Ac<RaporForm>("Raporlar", "rapor");
                break;
            case "ai":
                Ac<AnalizForm>("AI Analiz", "ai");
                break;
            case "ayarlar":
            case "sistem":
                Ac<AyarlarForm>("Sistem Ayarları", "ayarlar");
                break;
        }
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
        var logo = new Panel
        {
            Size = new Size(36, 36),
            BackColor = NightPitchTheme.Primary,
            Margin = new Padding(0, 4, 12, 0)
        };
        var titles = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = new Padding(0, 2, 0, 0),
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
        var ayar = SistemAyarlariStore.Yukle();
        _baslik.Text = "Gösterge Paneli";
        _baslik.Appearance.Font = NightPitchTheme.FontBody(9f);
        _baslik.Appearance.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _baslik.Appearance.Options.UseFont = true;
        _baslik.Appearance.Options.UseForeColor = true;
        titles.Controls.Add(_baslik);
        titles.Controls.Add(new Label
        {
            Text = ayar.TesisAdi,
            Font = NightPitchTheme.FontBody(8.5f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            BackColor = NightPitchTheme.SurfacePanel,
            Visible = false
        });
        left.Controls.Add(logo);
        left.Controls.Add(titles);

        var rol = Oturum.AdminMi ? "Süper Admin" : "Personel";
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
            Text = "  " + rol + "  ",
            Font = NightPitchTheme.FontLabel(8.5f),
            BackColor = NightPitchTheme.PrimaryContainer,
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(8, 4, 0, 0)
        });
        mid.Controls.Add(new Label
        {
            Text = Oturum.AktifKullanici?.AdSoyad ?? "",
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

    private Control BuildFooter()
    {
        return UiChrome.BottomBar(
            $"Kullanıcı: {Oturum.AktifKullanici?.AdSoyad} ({(Oturum.AdminMi ? "Süper Admin" : "Personel")}) • Şube: Merkez Tesis — İstanbul",
            $"{DateTime.Now:dd MMM yyyy • HH:mm} • Kasa: Açık");
    }

    private Control BuildSidebar()
    {
        _nav.Dock = DockStyle.Left;
        _nav.Width = 268;
        _nav.ViewType = AccordionControlViewType.Standard;
        _nav.ShowFilterControl = ShowFilterControl.Always;
        _nav.AllowItemSelection = true;
        _nav.ExpandElementMode = ExpandElementMode.Multiple;
        _nav.OptionsMinimizing.AllowMinimizing = true;
        _nav.OptionsMinimizing.NormalWidth = 268;
        _nav.ScrollBarMode = ScrollBarMode.Touch;
        _nav.ElementClick += NavTiklandi;

        if (Oturum.AdminMi)
        {
            var operasyon = Grup("Operasyon");
            Ekle(operasyon, "dashboard", "Gösterge Paneli");
            Ekle(operasyon, "rezervasyon", "Rezervasyonlar");
            Ekle(operasyon, "saha", "Saha Yönetimi");
            Ekle(operasyon, "musteri", "Müşteriler");

            var satis = Grup("Satış ve Kasa");
            Ekle(satis, "satis", "Ürün Satışı (POS)");
            Ekle(satis, "urun", "Ürün ve Stok");
            Ekle(satis, "kasa", "Kasa / Ödemeler");

            var analiz = Grup("Analiz");
            Ekle(analiz, "rapor", "Raporlar");
            Ekle(analiz, "ai", "AI Analiz (Gemini)");

            var sistem = Grup("Sistem");
            Ekle(sistem, "ayarlar", "Sistem Ayarları");

            _nav.Elements.AddRange([operasyon, satis, analiz, sistem]);
        }
        else
        {
            var tezgah = Grup("Tezgâh");
            Ekle(tezgah, "personel", "Ana Panel");
            Ekle(tezgah, "rezervasyon", "Rezervasyon");
            Ekle(tezgah, "satis", "Ürün Satışı (POS)");
            Ekle(tezgah, "kasa", "Kasa");
            Ekle(tezgah, "musteri", "Müşteri Hızlı Kayıt");
            _nav.Elements.Add(tezgah);
        }

        foreach (AccordionControlElement grup in _nav.Elements)
            grup.Expanded = true;

        return _nav;
    }

    private static AccordionControlElement Grup(string text) => new()
    {
        Text = text,
        Style = ElementStyle.Group
    };

    private void Ekle(AccordionControlElement grup, string key, string text)
    {
        var item = new AccordionControlElement
        {
            Text = text,
            Style = ElementStyle.Item,
            Tag = key
        };
        grup.Elements.Add(item);
        _ogeler[key] = item;
    }

    private void NavTiklandi(object sender, ElementClickEventArgs e)
    {
        if (e.Element.Style != ElementStyle.Item) return;
        if (e.Element.Tag is string key)
            Navigate(key);
    }

    private void Ac<TForm>(string title, string navKey) where TForm : Form
    {
        Text = $"HaliSaha Otomasyon Sistemi — {title}";
        _baslik.Text = title;
        if (_ogeler.TryGetValue(navKey, out var item))
            _nav.SelectedElement = item;

        var form = _services.GetRequiredService<TForm>();
        form.BackColor = NightPitchTheme.Surface;
        FormHost.ShowIn(_content, form);
    }
}
