using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Enums;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>C2 — Müşteri Ana Sayfa.</summary>
public class MusteriAnaSayfaForm : XtraForm
{
    private readonly IRezervasyonService _rezervasyonService;
    private readonly ISahaService _sahaService;
    private readonly Panel _nextCard = new() { Dock = DockStyle.Fill, BackColor = NightPitchTheme.SurfaceCard, Padding = new Padding(20) };
    private readonly FlowLayoutPanel _sahaHost = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        WrapContents = true,
        BackColor = NightPitchTheme.Surface
    };

    public MusteriAnaSayfaForm(IRezervasyonService rezervasyonService, ISahaService sahaService)
    {
        _rezervasyonService = rezervasyonService;
        _sahaService = sahaService;
        Text = "Ana Sayfa";
        FormBorderStyle = FormBorderStyle.None;
        NightPitchTheme.ApplyDarkForm(this);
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
            RowCount = 3
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 250));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        var hero = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = NightPitchTheme.SurfacePanel,
            Padding = new Padding(28),
            Margin = new Padding(0, 0, 16, 0)
        };
        var m = Oturum.AktifMusteri;
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        stack.Controls.Add(new Label
        {
            Text = $"  {m?.TakimAdi ?? "Takım"} • Hoş Geldin {m?.AdSoyad?.Split(' ').FirstOrDefault()}  ",
            Font = NightPitchTheme.FontLabel(9f),
            ForeColor = Color.FromArgb(0x00, 0x39, 0x1A),
            BackColor = NightPitchTheme.PrimaryContainer,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(0, 0, 0, 12)
        });
        stack.Controls.Add(new Label
        {
            Text = "Bu Akşam Saha Seni Bekliyor",
            Font = NightPitchTheme.FontDisplay(24f),
            ForeColor = NightPitchTheme.OnSurface,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        });
        stack.Controls.Add(new Label
        {
            Text = "Boş saatleri gör, saniyeler içinde saha ayırt ve maç öncesi su ile yelek siparişini hazırla.",
            Font = NightPitchTheme.FontBody(10f),
            ForeColor = NightPitchTheme.OnSurfaceMuted,
            AutoSize = true,
            MaximumSize = new Size(520, 0),
            Margin = new Padding(0, 0, 0, 16)
        });
        var btnRezerve = new SimpleButton { Text = "Hemen Saha Rezerve Et", Size = new Size(240, 48) };
        NightPitchTheme.StyleAccentButton(btnRezerve);
        btnRezerve.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");
        stack.Controls.Add(btnRezerve);
        hero.Controls.Add(stack);

        top.Controls.Add(hero, 0, 0);
        top.Controls.Add(_nextCard, 1, 0);

        root.Controls.Add(top, 0, 0);
        root.Controls.Add(new Label
        {
            Text = "Tesis Sahaları ve Bugünkü Müsaitlik",
            Font = NightPitchTheme.FontHeadline(14f),
            ForeColor = NightPitchTheme.OnSurface,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1);
        root.Controls.Add(_sahaHost, 0, 2);
        Controls.Add(root);
    }

    private async Task YukleAsync()
    {
        var musteriId = Oturum.AktifMusteri?.Id ?? 0;
        var rezervasyonlar = await _rezervasyonService.MusteriyeGoreListeleAsync(musteriId);
        var siradaki = rezervasyonlar
            .Where(x => (x.Durum == RezervasyonDurumu.Onaylandi || x.Durum == RezervasyonDurumu.Beklemede)
                        && x.BitisDateTime >= DateTime.Now)
            .OrderBy(x => x.BaslangicDateTime)
            .FirstOrDefault();

        _nextCard.Controls.Clear();
        var next = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        if (siradaki is null)
        {
            next.Controls.Add(Muted("SIRADAKİ MAÇIN"));
            next.Controls.Add(Title("Yaklaşan rezervasyon yok"));
            var btn = new SimpleButton { Text = "Saha Rezerve Et", Size = new Size(160, 40) };
            NightPitchTheme.StylePrimaryButton(btn);
            btn.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");
            next.Controls.Add(btn);
        }
        else
        {
            var kalan = siradaki.KalanTutar;
            next.Controls.Add(Muted("SIRADAKİ MAÇIN"));
            next.Controls.Add(Title(siradaki.Saha?.Ad ?? "Saha"));
            next.Controls.Add(new Label
            {
                Text = $"{(siradaki.Tarih.Date == DateTime.Today ? "Bugün" : siradaki.Tarih.ToString("dd MMM"))} • {siradaki.BaslangicSaati:hh\\:mm} – {siradaki.BitisSaati:hh\\:mm}",
                Font = NightPitchTheme.FontHeadline(13f),
                ForeColor = NightPitchTheme.Accent,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 8)
            });
            next.Controls.Add(Muted(kalan > 0
                ? $"Kalan ödeme: {kalan:N0} ₺ (Tesiste ödenebilir)"
                : "Ödeme tamamlandı"));

            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 12, 0, 0) };
            var btnExtra = new SimpleButton { Text = "Ekstra Sipariş Ver", Size = new Size(150, 40), Margin = new Padding(0, 0, 8, 0) };
            NightPitchTheme.StylePrimaryButton(btnExtra);
            btnExtra.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("siparis");
            var btnDetay = new SimpleButton { Text = "Maç Detayı", Size = new Size(120, 40) };
            NightPitchTheme.StyleGhostButton(btnDetay);
            btnDetay.Appearance.ForeColor = NightPitchTheme.OnCard;
            btnDetay.Appearance.BackColor = NightPitchTheme.SurfaceCard;
            btnDetay.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezervasyonlarim");
            actions.Controls.Add(btnExtra);
            actions.Controls.Add(btnDetay);
            next.Controls.Add(actions);
        }

        _nextCard.Controls.Add(next);

        var sahalar = await _sahaService.ListeleAsync();
        var bugun = await _rezervasyonService.ListeleAsync(DateTime.Today);
        _sahaHost.Controls.Clear();
        foreach (var s in sahalar)
        {
            var dolu = bugun
                .Where(r => r.SahaId == s.Id && r.Durum != RezervasyonDurumu.Iptal)
                .Select(r => r.BaslangicSaati)
                .ToHashSet();
            TimeSpan? sonrakiBos = null;
            for (var h = 18; h <= 23; h++)
            {
                var t = new TimeSpan(h, 0, 0);
                if (!dolu.Contains(t))
                {
                    sonrakiBos = t;
                    break;
                }
            }

            var card = new Panel
            {
                Size = new Size(340, 150),
                BackColor = NightPitchTheme.SurfaceCard,
                Margin = new Padding(0, 8, 16, 8),
                Padding = new Padding(16)
            };
            var inner = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            inner.Controls.Add(Title(s.Ad));
            inner.Controls.Add(new Label
            {
                Text = $"{s.SaatlikUcret:N0} ₺ / saat",
                Font = NightPitchTheme.FontLabel(11f),
                ForeColor = NightPitchTheme.Accent,
                AutoSize = true
            });
            inner.Controls.Add(Muted(string.IsNullOrWhiteSpace(s.Aciklama) ? "Halı saha" : s.Aciklama));
            inner.Controls.Add(new Label
            {
                Text = sonrakiBos is null ? "Bugün dolu" : $"Sonraki Boş: {sonrakiBos:hh\\:mm}",
                Font = NightPitchTheme.FontLabel(9f),
                ForeColor = NightPitchTheme.Accent,
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 0)
            });
            var btn = new SimpleButton { Text = "Saatleri Gör", Size = new Size(120, 36), Margin = new Padding(0, 8, 0, 0) };
            NightPitchTheme.StylePrimaryButton(btn);
            btn.Click += (_, _) => FormHost.ShellOf<MusteriShellForm>(this)?.Navigate("rezerve");
            inner.Controls.Add(btn);
            card.Controls.Add(inner);
            _sahaHost.Controls.Add(card);
        }
    }

    private static Label Muted(string text) => new()
    {
        Text = text,
        Font = NightPitchTheme.FontBody(9f),
        ForeColor = NightPitchTheme.OnCardMuted,
        AutoSize = true,
        MaximumSize = new Size(300, 0)
    };

    private static Label Title(string text) => new()
    {
        Text = text,
        Font = NightPitchTheme.FontHeadline(16f),
        ForeColor = NightPitchTheme.OnCard,
        AutoSize = true
    };
}
