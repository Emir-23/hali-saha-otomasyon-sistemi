using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

public class DashboardForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly IAnalizService _analizService;
    private readonly IKasaService _kasaService;
    private readonly IUrunService _urunService;
    private readonly LabelControl _lblHosgeldin = new();
    private readonly LabelControl _lblTarih = new();
    private readonly LabelControl _kpiRez = new();
    private readonly LabelControl _kpiKasa = new();
    private readonly LabelControl _kpiStok = new();
    private readonly LabelControl _kpiDoluluk = new();
    private readonly LabelControl _dikkat1 = new();
    private readonly LabelControl _dikkat2 = new();
    private readonly GridControl _grid;
    private readonly GridView _view;

    public DashboardForm(
        IRezervasyonService rezervasyonService,
        IAnalizService analizService,
        IKasaService kasaService,
        IUrunService urunService)
    {
        _rezervasyonService = rezervasyonService;
        _analizService = analizService;
        _kasaService = kasaService;
        _urunService = urunService;

        Text = "Gösterge Paneli";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);

        (_grid, _view) = DxGrid.Olustur();
        NightPitchTheme.StyleCardGrid(_grid, _view);

        BuildUi();
        Load += async (_, _) => await YukleAsync();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.Surface,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 5
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _lblHosgeldin.Text = $"Hoş Geldiniz, {Oturum.AktifKullanici?.AdSoyad}";
        _lblHosgeldin.Appearance.Font = NightPitchTheme.FontDisplay(22f);
        _lblHosgeldin.Appearance.ForeColor = NightPitchTheme.OnSurface;
        _lblHosgeldin.Appearance.Options.UseFont = true;
        _lblHosgeldin.Appearance.Options.UseForeColor = true;
        _lblHosgeldin.Dock = DockStyle.Fill;
        _lblHosgeldin.AutoSizeMode = LabelAutoSizeMode.None;

        _lblTarih.Text = DateTime.Now.ToString("dd MMMM yyyy, dddd' — Operasyon özeti'", new System.Globalization.CultureInfo("tr-TR"));
        _lblTarih.Appearance.ForeColor = NightPitchTheme.OnSurfaceMuted;
        _lblTarih.Appearance.Font = NightPitchTheme.FontBody(10f);
        _lblTarih.Appearance.Options.UseForeColor = true;
        _lblTarih.Appearance.Options.UseFont = true;
        _lblTarih.Dock = DockStyle.Fill;
        _lblTarih.AutoSizeMode = LabelAutoSizeMode.None;

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.Add(MakeAccent("＋  Yeni Rezervasyon", () => ParentNavigate("rezervasyon")));
        actions.Controls.Add(MakeGhost("Ürün Satışı", () => ParentNavigate("satis")));
        actions.Controls.Add(MakeGhost("Kasa", () => ParentNavigate("kasa")));
        actions.Controls.Add(MakeGhost("Saha Yönetimi", () => ParentNavigate("saha")));
        actions.Controls.Add(MakeGhost("AI Analiz", () => ParentNavigate("ai")));
        actions.Controls.Add(MakeGhost("Raporlar", () => ParentNavigate("rapor")));
        actions.Controls.Add(MakeGhost("Yenile", () => _ = YukleAsync()));

        var kpis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        for (var i = 0; i < 4; i++)
            kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        kpis.Controls.Add(MakeKpiCard("Bugünkü Rezervasyon", _kpiRez), 0, 0);
        kpis.Controls.Add(MakeKpiCard("Günlük Kasa", _kpiKasa), 1, 0);
        kpis.Controls.Add(MakeKpiCard("Kritik Stok", _kpiStok), 2, 0);
        kpis.Controls.Add(MakeKpiCard("Ortalama Doluluk", _kpiDoluluk), 3, 0);

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));

        var tableCard = NightPitchTheme.CreateCardPanel();
        tableCard.Dock = DockStyle.Fill;
        tableCard.Margin = new Padding(0, 0, 12, 0);
        var tableTitle = new Label
        {
            Text = "Bugünkü Rezervasyonlar",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnCard,
            BackColor = NightPitchTheme.SurfaceCard,
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 12, 0, 0)
        };
        _grid.Dock = DockStyle.Fill;
        tableCard.Controls.Add(_grid);
        tableCard.Controls.Add(tableTitle);

        var dikkat = new Panel { Dock = DockStyle.Fill, BackColor = NightPitchTheme.SurfacePanel, Padding = new Padding(16) };
        var dikkatTitle = new Label
        {
            Text = "Dikkat",
            Font = NightPitchTheme.FontHeadline(12f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Top,
            Height = 36
        };
        StyleDikkat(_dikkat1);
        StyleDikkat(_dikkat2);
        _dikkat1.Dock = DockStyle.Top;
        _dikkat1.Height = 96;
        _dikkat2.Dock = DockStyle.Top;
        _dikkat2.Height = 96;
        dikkat.Controls.Add(_dikkat2);
        dikkat.Controls.Add(_dikkat1);
        dikkat.Controls.Add(dikkatTitle);

        bottom.Controls.Add(tableCard, 0, 0);
        bottom.Controls.Add(dikkat, 1, 0);

        root.Controls.Add(_lblHosgeldin, 0, 0);
        root.Controls.Add(_lblTarih, 0, 1);
        root.Controls.Add(actions, 0, 2);
        root.Controls.Add(kpis, 0, 3);
        root.Controls.Add(bottom, 0, 4);
        Controls.Add(root);
    }

    private static void StyleDikkat(LabelControl lbl)
    {
        lbl.AutoSizeMode = LabelAutoSizeMode.None;
        lbl.Appearance.BackColor = NightPitchTheme.SurfacePanelElevated;
        lbl.Appearance.ForeColor = NightPitchTheme.OnSurface;
        lbl.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        lbl.Appearance.Options.UseBackColor = true;
        lbl.Appearance.Options.UseForeColor = true;
        lbl.Padding = new Padding(10);
        lbl.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        lbl.Margin = new Padding(0, 0, 0, 12);
    }

    private Panel MakeKpiCard(string title, LabelControl valueLabel)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 0),
            BackColor = NightPitchTheme.SurfaceCard,
            Padding = new Padding(16)
        };
        var t = new Label
        {
            Text = title,
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = NightPitchTheme.OnCardMuted,
            AutoSize = true,
            Location = new Point(16, 14)
        };
        valueLabel.Appearance.Font = NightPitchTheme.FontDisplay(18f);
        valueLabel.Appearance.ForeColor = NightPitchTheme.OnCard;
        valueLabel.Appearance.Options.UseFont = true;
        valueLabel.Appearance.Options.UseForeColor = true;
        valueLabel.Location = new Point(16, 48);
        valueLabel.Text = "—";
        card.Controls.Add(t);
        card.Controls.Add(valueLabel);
        return card;
    }

    private SimpleButton MakeAccent(string text, Action onClick)
    {
        var b = new SimpleButton { Text = text, Size = new Size(180, 52), Margin = new Padding(0, 0, 8, 0) };
        NightPitchTheme.StyleAccentButton(b);
        b.Click += (_, _) => onClick();
        return b;
    }

    private SimpleButton MakeGhost(string text, Action onClick)
    {
        var b = new SimpleButton { Text = text, Size = new Size(130, 52), Margin = new Padding(0, 0, 8, 0) };
        NightPitchTheme.StyleGhostButton(b);
        b.Click += (_, _) => onClick();
        return b;
    }

    private void ParentNavigate(string key)
    {
        Control? c = Parent;
        while (c is not null && c is not MainForm)
            c = c.Parent;
        if (c is MainForm main)
            main.Navigate(key);
    }

    private async Task YukleAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var bugun = DateTime.Today;
            var rezervasyonlar = await _rezervasyonService.ListeleAsync(bugun);
            var aktif = rezervasyonlar.Where(x => x.Durum != RezervasyonDurumu.Iptal).ToList();
            var kasa = await _kasaService.GunlukOzetAsync(bugun);
            var kritik = await _urunService.KritikStokListeleAsync();
            var doluluklar = await _analizService.TumSahalarGunlukAsync(bugun);
            var ort = doluluklar.Count == 0 ? 0 : doluluklar.Average(x => x.DolulukYuzdesi);

            _kpiRez.Text = $"{aktif.Count} Maç";
            _kpiKasa.Text = $"{kasa.ToplamTahsilat:N0} ₺";
            _kpiStok.Text = $"{kritik.Count} Ürün";
            _kpiDoluluk.Text = $"%{ort:0.#}";

            DxGrid.Bind(_grid, aktif.Select(r => new
            {
                Saat = $"{r.BaslangicSaati:hh\\:mm} – {r.BitisSaati:hh\\:mm}",
                Saha = r.Saha.Ad,
                Musteri = r.Musteri.AdSoyad,
                Telefon = r.Musteri.Telefon,
                Tutar = $"{r.Tutar:N0} ₺",
                Durum = r.Durum.ToString()
            }).ToList());

            _dikkat1.Text = kritik.Count == 0
                ? "Kritik Stok\nSorun yok — stok seviyeleri normal."
                : $"Kritik Stok\n{string.Join(", ", kritik.Take(3).Select(x => $"{x.Ad} ({x.StokAdedi})"))}";

            var bos = doluluklar.OrderBy(x => x.DolulukYuzdesi).FirstOrDefault();
            _dikkat2.Text = bos is null
                ? "Boş Saat Uyarısı\nSaha verisi yok."
                : $"Boş Saat Uyarısı\n{bos.SahaAdi} doluluk %{bos.DolulukYuzdesi}. Boş slot: {bos.BosSlot}";
        });
    }
}
