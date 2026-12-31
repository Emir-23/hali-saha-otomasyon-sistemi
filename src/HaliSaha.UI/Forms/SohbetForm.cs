using DevExpress.XtraEditors;
using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Forms;

/// <summary>
/// Yapay zekâ sohbeti. Sahibin ve müşterinin sayfaları bundan türer; cevabın neye dayanacağını servis belirler.
/// Soru sorulmadan önce karşılama ve örnek sorular, sonrasında konuşma görünür.
/// </summary>
public abstract class SohbetForm : SayfaForm
{
    private readonly ISohbetService _sohbetService;
    private readonly Sohbet _sohbet = Oturum.Sohbet;
    private readonly SohbetAkisi _akis = new();
    private readonly SohbetKarsilama _karsilama;
    private readonly TextEdit _txtSoru = new();
    private readonly SimpleButton _btnGonder, _btnYeni;
    private readonly SimpleButton[] _ornekler;
    private readonly TableLayoutPanel _duzen;

    protected SohbetForm(ISohbetService sohbetService, string karsilama, string aciklama, string uyari, OrnekSoru[] sorular)
    {
        _sohbetService = sohbetService;
        _karsilama = new SohbetKarsilama(karsilama, aciklama, sorular, Sor);
        _akis.Dugmeler = mesaj => OnerilenSayfalar(mesaj.Metin).Select(SayfaDugmesi);

        _txtSoru.Properties.NullValuePrompt = "Bir soru yazın";
        _txtSoru.Properties.MaxLength = 500;
        _txtSoru.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Sor(_txtSoru.Text);
        };
        _btnGonder = new YuvarlakDugme { TamYuvarlak = true, AccessibleName = "Gönder", ToolTip = "Gönder" };
        Tema.StyleAccentButton(_btnGonder);
        _btnGonder.ImageOptions.Image = Simge.Ciz(Simge.Yukari, 18, Color.White);
        _btnGonder.Click += (_, _) => Sor(_txtSoru.Text);
        _btnYeni = UiChrome.Dugme("Yeni Sohbet", DugmeTuru.Sade, _sohbet.Temizle, Simge.Arti);
        _ornekler = [.. sorular.Select(s => Hap(UiChrome.Dugme(s.Soru, DugmeTuru.Sade, () => Sor(s.Soru)), Tema.SurfaceCard, 36))];

        var orta = new Panel();
        orta.Controls.Add(_akis);
        orta.Controls.Add(_karsilama);
        var not = UiChrome.Yazi(uyari, 9.5f, Tema.OnSurfaceMuted, 22);
        not.TextAlign = ContentAlignment.MiddleCenter;
        _duzen = UiChrome.Alt(0, (0, orta), (46, UiChrome.EnFazla(OrnekSatiri(), SohbetAkisi.SutunEni, ortala: true)),
            (62, UiChrome.EnFazla(new MesajKutusu(_txtSoru, _btnGonder), SohbetAkisi.SutunEni, ortala: true)), (24, not));
        Controls.Add(_duzen);

        _sohbet.Degisti += Yenile;
        Disposed += (_, _) => _sohbet.Degisti -= Yenile;
        Load += async (_, _) =>
        {
            Yenile();
            BeginInvoke(() => _txtSoru.Focus());
            await Calistir(async () =>
            {
                if (await HazirMiAsync()) Ustte(_btnYeni);
            });
        };
    }

    /// <summary>Sohbet henüz kullanılamıyorsa false döner.</summary>
    protected virtual Task<bool> HazirMiAsync() => Task.FromResult(true);

    /// <summary>Cevapta "Kasa sayfası" gibi adı geçen sayfalar; cevabın altında düğme olur.</summary>
    protected virtual IEnumerable<Sayfa> OnerilenSayfalar(string cevap) => Kabuk?.GecenSayfalar(cevap) ?? [];

    private SimpleButton SayfaDugmesi(Sayfa s) =>
        Hap(UiChrome.Dugme(s.Baslik, DugmeTuru.Ikincil, () => Git(s.Anahtar), s.Simge), Tema.YesilZemin, 38);

    private static YuvarlakDugme Hap(SimpleButton dugme, Color zemin, int boy)
    {
        var d = (YuvarlakDugme)dugme;
        d.TamYuvarlak = true;
        d.Height = boy.Px();
        d.Appearance.BackColor = zemin;
        d.Appearance.Font = Tema.FontLabel(10f);
        if (zemin == Tema.SurfaceCard) d.Kenar = Tema.Vurgu;
        d.Width = TextRenderer.MeasureText(d.Text, d.Appearance.Font).Width + (d.ImageOptions.Image is null ? 26 : 50).Px();
        return d;
    }

    /// <summary>Konuşma sürerken yazı kutusunun üstünde duran örnek sorular. Dar pencerede sığmayanlar gizlenir.</summary>
    private Panel OrnekSatiri()
    {
        var p = new Panel();
        p.Controls.AddRange(_ornekler);
        p.Layout += (_, _) =>
        {
            var x = 6.Px();
            foreach (var b in _ornekler)
            {
                b.Location = new Point(x, 2.Px());
                x += b.Width + 8.Px();
                b.Visible = x <= p.Width + 8.Px();
            }
        };
        return p;
    }

    private async void Sor(string soru)
    {
        soru = soru.Trim();
        if (soru == "" || _sohbet.Bekliyor) return;
        _txtSoru.Text = "";
        _txtSoru.Focus();
        if (!await _sohbet.SorAsync(soru, _sohbetService) && !IsDisposed && _txtSoru.Text == "")
            _txtSoru.Text = soru; // Cevap alınamadıysa yeniden yazdırmaz
    }

    private void Yenile()
    {
        var basladi = _sohbet.Mesajlar.Count > 0;
        if (basladi) UiChrome.SatirGoster(_duzen, 1, 46.Px());
        else UiChrome.SatirGizle(_duzen, 1);
        _akis.Visible = basladi;
        _karsilama.Visible = !basladi;
        _akis.Goster(_sohbet.Mesajlar, _sohbet.Bekliyor);
        _btnGonder.Enabled = !_sohbet.Bekliyor;
        if (!_btnYeni.IsDisposed) (_btnYeni.Visible, _btnYeni.Enabled) = (basladi, !_sohbet.Bekliyor);
    }

    /// <summary>Başka sayfaya geçilince kabuk bu sayfayı çıkarır; açık kalmış sohbete bağlı durmasın.</summary>
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent is null) _sohbet.Degisti -= Yenile;
    }
}
