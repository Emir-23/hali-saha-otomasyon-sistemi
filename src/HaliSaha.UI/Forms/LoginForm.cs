using DevExpress.Utils;
using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>A1 + C1 — üç giriş: Süper Admin, Personel, Müşteri.</summary>
public class LoginForm : XtraForm
{
    private readonly IAuthService _auth;
    private readonly IMusteriService _musteriService;

    private readonly SimpleButton _tabAdmin = new();
    private readonly SimpleButton _tabPersonel = new();
    private readonly SimpleButton _tabMusteri = new();
    private readonly SimpleButton _tabGiris = new();
    private readonly SimpleButton _tabKayit = new();
    private readonly SimpleButton _btnGiris = new();

    private readonly Panel _personelAlan = new() { Dock = DockStyle.Fill };
    private readonly Panel _musteriAlan = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly Panel _kayitEk = new() { Dock = DockStyle.Top, Height = 156, Visible = false };

    private readonly TextEdit _txtUser = new();
    private readonly TextEdit _txtPass = new();
    private readonly TextEdit _txtTelefon = new();
    private readonly TextEdit _txtMusteriSifre = new();
    private readonly TextEdit _txtAdSoyad = new();
    private readonly TextEdit _txtTakim = new();
    private readonly CheckEdit _chkSifre = new() { Text = "Şifreyi göster" };
    private readonly CheckEdit _chkMusteriSifre = new() { Text = "Şifreyi göster" };
    private readonly Label _lblHint = new();
    private readonly LabelControl _lblRolAciklama = new();

    private string _rol = "admin";
    private bool _kayitModu;

    public LoginForm(IAuthService auth, IMusteriService musteriService)
    {
        _auth = auth;
        _musteriService = musteriService;
        Text = "HaliSaha — Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1080, 700);
        MinimumSize = new Size(980, 640);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        NightPitchTheme.ApplyDarkForm(this);
        BuildUi();
        SetRol("admin");
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = NightPitchTheme.Surface
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));

        root.Controls.Add(BuildSol(), 0, 0);
        root.Controls.Add(BuildSag(), 1, 0);
        Controls.Add(root);
        AcceptButton = _btnGiris;
    }

    private Control BuildSol()
    {
        var sol = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfacePanel,
            Padding = new Padding(40, 48, 32, 32)
        };

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = NightPitchTheme.SurfacePanel
        };

        stack.Controls.Add(new Panel
        {
            Size = new Size(52, 52),
            BackColor = NightPitchTheme.Primary,
            Margin = new Padding(0, 0, 0, 20)
        });
        stack.Controls.Add(new Label
        {
            Text = "HaliSaha",
            Font = NightPitchTheme.FontDisplay(28f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            BackColor = NightPitchTheme.SurfacePanel
        });
        stack.Controls.Add(new Label
        {
            Text = "Halı saha rezervasyon, kasa ve müşteri işlemleri tek ekranda.",
            Font = NightPitchTheme.FontBody(11f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            MaximumSize = new Size(340, 0),
            Margin = new Padding(0, 8, 0, 28),
            BackColor = NightPitchTheme.SurfacePanel
        });
        stack.Controls.Add(new Label
        {
            Text = "Giriş türünü seçin",
            Font = NightPitchTheme.FontLabel(10f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = NightPitchTheme.SurfacePanel
        });

        SetupRolKart(_tabAdmin, "Süper Admin", "Tüm menüler, raporlar ve ayarlar", () => SetRol("admin"));
        SetupRolKart(_tabPersonel, "Personel", "Tezgâh, rezervasyon, POS ve kasa", () => SetRol("personel"));
        SetupRolKart(_tabMusteri, "Müşteri", "Saha ayırt, sipariş ve profil", () => SetRol("musteri"));
        stack.Controls.Add(_tabAdmin);
        stack.Controls.Add(_tabPersonel);
        stack.Controls.Add(_tabMusteri);

        _lblRolAciklama.AutoSizeMode = LabelAutoSizeMode.None;
        _lblRolAciklama.Size = new Size(340, 48);
        _lblRolAciklama.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblRolAciklama.Appearance.Font = NightPitchTheme.FontBody(9.5f);
        _lblRolAciklama.Appearance.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblRolAciklama.Appearance.Options.UseFont = true;
        _lblRolAciklama.Appearance.Options.UseForeColor = true;
        _lblRolAciklama.Margin = new Padding(0, 16, 0, 0);
        stack.Controls.Add(_lblRolAciklama);

        sol.Controls.Add(stack);
        return sol;
    }

    private Control BuildSag()
    {
        var sag = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.Surface,
            Padding = new Padding(56, 56, 56, 40)
        };

        var card = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Default,
            Padding = new Padding(28)
        };

        var baslik = new Label
        {
            Text = "Hesabınıza giriş yapın",
            Dock = DockStyle.Top,
            Height = 36,
            Font = NightPitchTheme.FontHeadline(16f),
            ForeColor = NightPitchTheme.OnSurface
        };

        BuildPersonelAlan();
        BuildMusteriAlan();
        card.Controls.Add(_musteriAlan);
        card.Controls.Add(_personelAlan);
        card.Controls.Add(baslik);
        sag.Controls.Add(card);
        return sag;
    }

    private void SetupRolKart(SimpleButton btn, string baslik, string aciklama, Action click)
    {
        btn.Text = $"{baslik}\n{aciklama}";
        btn.Size = new Size(340, 72);
        btn.Margin = new Padding(0, 0, 0, 10);
        btn.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        btn.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        btn.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        btn.Padding = new Padding(16, 8, 12, 8);
        btn.Click += (_, _) => click();
    }

    private void BuildPersonelAlan()
    {
        var stack = FieldStack();
        stack.Padding = new Padding(0, 16, 0, 0);
        stack.Controls.Add(Field("Kullanıcı adı", _txtUser, "Kullanıcı adınız"));
        stack.Controls.Add(Field("Şifre", _txtPass, "Şifreniz", password: true));

        _chkSifre.Properties.AutoWidth = true;
        _chkSifre.Margin = new Padding(0, 4, 0, 12);
        _chkSifre.CheckedChanged += (_, _) =>
            _txtPass.Properties.UseSystemPasswordChar = !_chkSifre.Checked;
        stack.Controls.Add(_chkSifre);

        _btnGiris.Text = "Giriş Yap";
        _btnGiris.Width = 360;
        _btnGiris.Height = 48;
        _btnGiris.Margin = new Padding(0, 8, 0, 12);
        NightPitchTheme.StyleAccentButton(_btnGiris);
        _btnGiris.Click += async (_, _) => await GirisAsync();

        _lblHint.AutoSize = true;
        _lblHint.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblHint.Font = NightPitchTheme.FontBody(9f);
        _lblHint.Margin = new Padding(0, 4, 0, 0);

        stack.Controls.Add(_btnGiris);
        stack.Controls.Add(_lblHint);
        _personelAlan.Controls.Add(stack);
    }

    private void BuildMusteriAlan()
    {
        var mode = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 12, 0, 0)
        };
        mode.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        mode.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _tabGiris.Text = "Giriş Yap";
        _tabKayit.Text = "Kayıt Ol";
        _tabGiris.Dock = DockStyle.Fill;
        _tabKayit.Dock = DockStyle.Fill;
        _tabGiris.Margin = new Padding(0, 0, 6, 8);
        _tabKayit.Margin = new Padding(6, 0, 0, 8);
        _tabGiris.Click += (_, _) => SetKayit(false);
        _tabKayit.Click += (_, _) => SetKayit(true);
        mode.Controls.Add(_tabGiris, 0, 0);
        mode.Controls.Add(_tabKayit, 1, 0);

        var kayitStack = FieldStack();
        kayitStack.Controls.Add(Field("Ad Soyad", _txtAdSoyad, "Adınız Soyadınız"));
        kayitStack.Controls.Add(Field("Takım adı (isteğe bağlı)", _txtTakim, "Örn. Yıldızlar FC"));
        _kayitEk.Controls.Add(kayitStack);

        var rest = FieldStack();
        rest.Controls.Add(Field("Telefon numarası", _txtTelefon, "05XX XXX XX XX"));
        rest.Controls.Add(Field("Şifre", _txtMusteriSifre, "Şifreniz", password: true));
#if DEBUG
        _txtTelefon.Text = "0532 418 92 10";
        _txtMusteriSifre.Text = "123456";
#endif

        _chkMusteriSifre.Properties.AutoWidth = true;
        _chkMusteriSifre.Margin = new Padding(0, 4, 0, 12);
        _chkMusteriSifre.CheckedChanged += (_, _) =>
            _txtMusteriSifre.Properties.UseSystemPasswordChar = !_chkMusteriSifre.Checked;
        rest.Controls.Add(_chkMusteriSifre);

        var btn = new SimpleButton
        {
            Text = "Müşteri Girişi",
            Width = 360,
            Height = 48,
            Name = "btnMusteriGiris",
            Margin = new Padding(0, 8, 0, 8)
        };
        NightPitchTheme.StyleAccentButton(btn);
        btn.Click += async (_, _) => await MusteriGirisAsync(btn);

        var note = new Label
        {
#if DEBUG
            Text = "Demo müşteri: 0532 418 92 10 / 123456",
#endif
            AutoSize = true,
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            Font = NightPitchTheme.FontBody(9f)
        };

        rest.Controls.Add(btn);
        rest.Controls.Add(note);

        _musteriAlan.Controls.Add(rest);
        _musteriAlan.Controls.Add(_kayitEk);
        _musteriAlan.Controls.Add(mode);
    }

    private static FlowLayoutPanel FieldStack()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };
    }

    private static Panel Field(string label, TextEdit edit, string prompt, bool password = false)
    {
        var p = new Panel { Width = 360, Height = 72, Margin = new Padding(0, 0, 0, 8) };
        var lbl = new Label
        {
            Text = label,
            Dock = DockStyle.Top,
            Height = 22,
            ForeColor = NightPitchTheme.OnSurface,
            Font = NightPitchTheme.FontLabel(10f)
        };
        edit.Dock = DockStyle.Top;
        edit.Height = 40;
        edit.Properties.NullValuePrompt = prompt;
        edit.Properties.UseSystemPasswordChar = password;
        NightPitchTheme.StyleInput(edit);
        p.Controls.Add(edit);
        p.Controls.Add(lbl);
        p.Resize += (_, _) =>
        {
            edit.Width = p.Width;
            lbl.Width = p.Width;
        };
        return p;
    }

    private void SetRol(string rol)
    {
        _rol = rol;
        StyleRole(_tabAdmin, rol == "admin");
        StyleRole(_tabPersonel, rol == "personel");
        StyleRole(_tabMusteri, rol == "musteri");

        var musteri = rol == "musteri";
        _musteriAlan.Visible = musteri;
        _personelAlan.Visible = !musteri;

        if (rol == "admin")
        {
            DemoDoldur("admin", "admin123");
            _lblRolAciklama.Text = "Süper Admin tüm yönetim ekranlarına erişir.";
        }
        else if (rol == "personel")
        {
            DemoDoldur("gorevli", "gorevli123");
            _lblRolAciklama.Text = "Personel tezgâh, rezervasyon, satış ve kasa işlemlerini yapar.";
        }
        else
        {
            _lblRolAciklama.Text = "Müşteri boş saatlerden saha ayırt eder ve sipariş verir.";
        }

        AcceptButton = musteri
            ? _musteriAlan.Controls.Find("btnMusteriGiris", true).OfType<SimpleButton>().FirstOrDefault()
            : _btnGiris;
        SetKayit(_kayitModu && musteri);
    }

    /// <summary>Demo bilgileri yalnızca Debug derlemesinde doldurulur; Release'te alanlar boş gelir.</summary>
    private void DemoDoldur(string kullanici, string sifre)
    {
#if DEBUG
        _txtUser.Text = kullanici;
        _txtPass.Text = sifre;
        _lblHint.Text = $"Demo: {kullanici} / {sifre}";
#else
        _txtUser.Text = "";
        _txtPass.Text = "";
#endif
    }

    private static void StyleRole(SimpleButton btn, bool aktif)
    {
        if (aktif) NightPitchTheme.StylePrimaryButton(btn);
        else NightPitchTheme.StyleGhostButton(btn);
        btn.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        btn.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        btn.Appearance.Options.UseTextOptions = true;
    }

    private void SetKayit(bool kayit)
    {
        _kayitModu = kayit;
        _kayitEk.Visible = kayit;
        if (kayit)
        {
            NightPitchTheme.StyleGhostButton(_tabGiris);
            NightPitchTheme.StylePrimaryButton(_tabKayit);
        }
        else
        {
            NightPitchTheme.StylePrimaryButton(_tabGiris);
            NightPitchTheme.StyleGhostButton(_tabKayit);
        }

        var btn = _musteriAlan.Controls.Find("btnMusteriGiris", true).OfType<SimpleButton>().FirstOrDefault();
        if (btn is not null)
            btn.Text = kayit ? "Hesap Oluştur" : "Müşteri Girişi";
    }

    private async Task GirisAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var user = await _auth.GirisYapAsync(_txtUser.Text.Trim(), _txtPass.Text);
            if (user is null)
            {
                XtraMessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Giriş");
                return;
            }

            if (_rol == "admin" && user.Rol != KullaniciRol.Admin)
            {
                XtraMessageBox.Show("Bu hesap Süper Admin değil. Personel girişini seçin.", "Giriş");
                return;
            }

            if (_rol == "personel" && user.Rol != KullaniciRol.Gorevli)
            {
                XtraMessageBox.Show("Bu hesap personel değil. Süper Admin girişini seçin.", "Giriş");
                return;
            }

            Oturum.Baslat(user);
            DialogResult = DialogResult.OK;
            Close();
        }, _btnGiris);
    }

    private async Task MusteriGirisAsync(SimpleButton btn)
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            if (_kayitModu)
            {
                var m = await _musteriService.KayitOlAsync(
                    _txtAdSoyad.Text.Trim(),
                    _txtTelefon.Text.Trim(),
                    _txtMusteriSifre.Text,
                    _txtTakim.Text.Trim());
                Oturum.BaslatMusteri(m);
            }
            else
            {
                var m = await _musteriService.GirisYapAsync(_txtTelefon.Text.Trim(), _txtMusteriSifre.Text);
                if (m is null)
                {
                    XtraMessageBox.Show("Telefon veya şifre hatalı.", "Giriş");
                    return;
                }
                Oturum.BaslatMusteri(m);
            }

            DialogResult = DialogResult.OK;
            Close();
        }, btn);
    }
}
