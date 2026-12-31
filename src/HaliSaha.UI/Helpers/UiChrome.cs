using DevExpress.XtraEditors;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Helpers;

public enum DugmeTuru { Ana, Ikincil, Sade, Tehlike, Beyaz, YesilUstu }

/// <summary>Ekranların ortak yapı taşları: düğme, form alanı, yan yana ve alt alta yerleşim.</summary>
public static class UiChrome
{
    /// <summary>Yazısı ve simgesi kadar genişleyen düğme.</summary>
    public static SimpleButton Dugme(string metin, DugmeTuru tur, Action tikla, string? simge = null)
    {
        var b = new YuvarlakDugme { Text = metin, Height = 46.Px() };
        Action<SimpleButton> stil = tur switch
        {
            DugmeTuru.Ana => Tema.StyleAccentButton,
            DugmeTuru.Ikincil => Tema.StylePrimaryButton,
            DugmeTuru.Tehlike => Tema.StyleDangerButton,
            DugmeTuru.Beyaz => Tema.StyleBeyazButton,
            DugmeTuru.YesilUstu => Tema.StyleYesilUstuButton,
            _ => Tema.StyleGhostButton
        };
        stil(b);
        if (simge is not null)
        {
            b.ImageOptions.Image = Simge.Ciz(simge, 16, b.Appearance.ForeColor);
        }
        b.Width = metin == "" ? 46.Px()
            : TextRenderer.MeasureText(metin, b.Appearance.Font).Width + (simge is null ? 38 : 62).Px();
        b.Click += (_, _) => tikla();
        b.EnabledChanged += (_, _) =>
        {
            if (b.Enabled) stil(b);
            else Tema.StyleDisabledButton(b);
            if (simge is not null) b.ImageOptions.Image = Simge.Ciz(simge, 16, b.Appearance.ForeColor);
        };
        return b;
    }

    /// <summary>Geniş kartlarda düğmeyi ekran boyunca uzatmak yerine sağda tutar.</summary>
    public static Panel Sagda(SimpleButton b)
    {
        var p = new Panel { Dock = DockStyle.Top, Height = b.Height };
        b.Width = 240.Px();
        b.Dock = DockStyle.Right;
        p.Controls.Add(b);
        return p;
    }

    /// <summary>Araç satırında ve kart başlığında duran, yuvarlak çerçeveli yazı veya tarih kutusu.</summary>
    public static GirdiKutusu Kutu(BaseEdit editor, int en) => new(editor) { Width = en.Px() };

    /// <summary>Üstte başlık, altta düzenleyici olan form alanı.</summary>
    public static Panel Alan(string baslik, Control editor, int memoBoyu = 96)
    {
        if (editor is BaseEdit kutu) editor = new GirdiKutusu(kutu) { Height = (kutu is MemoEdit ? memoBoyu : 46).Px() };
        var p = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Height = 40.Px() + editor.Height, MinimumSize = new Size(0, 40.Px() + editor.Height) };
        editor.Dock = DockStyle.Top;
        p.Controls.Add(editor);
        p.Controls.Add(Yazi(baslik, 10f, Tema.OnCardMuted, 26));
        return p;
    }

    public static Etiket Yazi(string metin, float punto = 10.5f, Color? renk = null, int boy = 24, bool kalin = false) => new()
    {
        Text = metin,
        Dock = DockStyle.Top,
        Height = boy.Px(),
        Font = kalin ? Tema.FontHeadline(punto) : Tema.FontBody(punto),
        ForeColor = renk ?? Tema.OnCard,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public static Panel Bosluk(int boy) => new() { Dock = DockStyle.Top, Height = boy.Px() };

    /// <summary>
    /// Yan yana yerleşim. Olcu &gt; 0: sabit genişlik (%100 ölçekte piksel). Olcu ≤ 0: kalan alandan pay.
    /// İçeriği kadar yükselen kartların alt kenarı hizalanır: en uzunu boyu belirler, diğerleri ona uyar.
    /// </summary>
    public static TableLayoutPanel Yan(int bosluk, params (int Olcu, Control Parca)[] parcalar)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, RowCount = 1, ColumnCount = parcalar.Length };
        var boy = parcalar.Max(x => x.Parca.Height); // Parçalar yerleşince yükseklikleri değişir
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (var i = 0; i < parcalar.Length; i++)
        {
            var (olcu, parca) = parcalar[i];
            var son = i == parcalar.Length - 1;
            t.ColumnStyles.Add(olcu > 0
                ? new ColumnStyle(SizeType.Absolute, (olcu + (son ? 0 : bosluk)).Px())
                : new ColumnStyle(SizeType.Percent, olcu == 0 ? 100 : -olcu));
            parca.Margin = new Padding(0, 0, son ? 0 : bosluk.Px(), 0);
            parca.Dock = DockStyle.Fill;
            t.Controls.Add(parca, i, 0);
        }
        t.Height = boy;
        if (parcalar[^1].Olcu is >= 300 and var sagSutun)
            t.SizeChanged += (_, _) => t.ColumnStyles[^1].Width = sagSutun.Px() * Math.Clamp(t.Width / (float)1250.Px(), 0.84f, 1f); // Küçük pencerede sağ sütun daralır
        AltlariHizala(t, parcalar.Select(x => x.Parca is TableLayoutPanel { ColumnCount: 1 } alt ? alt.GetControlFromPosition(0, alt.RowCount - 1) : x.Parca)
            .OfType<IBoyuUyan>().ToList());
        return t;
    }

    private static void AltlariHizala(TableLayoutPanel yan, List<IBoyuUyan> parcalar)
    {
        if (parcalar.Count < 2) return;
        var calisiyor = false;
        int Ust(Control c) => c == yan || c.Parent is null ? 0 : c.Top + Ust(c.Parent);
        void Hizala()
        {
            if (calisiyor || yan.Height == 0) return;
            calisiyor = true;
            var sutunlar = parcalar.OfType<KartSutunu>().ToList();
            if (sutunlar.Count == parcalar.Count && sutunlar[0].Kartlar.Count > 1 && sutunlar.All(s => s.Kartlar.Count == sutunlar[0].Kartlar.Count))
            {
                // Aynı sayıda kartı olan sütunlarda her satır kendi içinde eşitlenir.
                for (var i = 0; i < sutunlar[0].Kartlar.Count; i++)
                {
                    var boy = sutunlar.Max(s => s.Kartlar[i].DogalBoy);
                    foreach (var s in sutunlar) s.Kartlar[i].Esnet(boy);
                }
            }
            else
            {
                var alt = parcalar.Max(p => Ust((Control)p) + Math.Min(p.DogalBoy, ((Control)p).Height));
                foreach (var p in parcalar) p.Uzat(alt - Ust((Control)p));
            }
            calisiyor = false;
        }
        foreach (var p in parcalar)
        {
            p.DogalBoyDegisti += Hizala;
            ((Control)p).SizeChanged += (_, _) => Hizala();
        }
    }

    /// <summary>Alt alta yerleşim. Ölçü kuralı <see cref="Yan"/> ile aynıdır, yükseklik için.</summary>
    public static TableLayoutPanel Alt(int bosluk, params (int Olcu, Control Parca)[] parcalar)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 1, RowCount = parcalar.Length };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < parcalar.Length; i++)
        {
            var (olcu, parca) = parcalar[i];
            var son = i == parcalar.Length - 1;
            t.RowStyles.Add(olcu > 0
                ? new RowStyle(SizeType.Absolute, (olcu + (son ? 0 : bosluk)).Px())
                : new RowStyle(SizeType.Percent, olcu == 0 ? 100 : -olcu));
            parca.Margin = new Padding(0, 0, 0, son ? 0 : bosluk.Px());
            parca.Dock = DockStyle.Fill;
            t.Controls.Add(parca, 0, i);
        }
        return t;
    }

    /// <summary><see cref="Alt"/> yerleşimindeki sabit bir satırın yüksekliğini içeriğe göre değiştirir (gerçek piksel).</summary>
    public static void SatirBoyu(TableLayoutPanel alt, int satir, int boy) =>
        alt.RowStyles[satir].Height = boy + alt.GetControlFromPosition(0, satir)!.Margin.Bottom;

    /// <summary>Boş kalan bir satırı ve boşluğunu gizler.</summary>
    public static void SatirGizle(TableLayoutPanel alt, int satir)
    {
        alt.GetControlFromPosition(0, satir)!.Visible = false;
        alt.RowStyles[satir].Height = 0;
    }

    public static void SatirGoster(TableLayoutPanel alt, int satir, int boy)
    {
        SatirBoyu(alt, satir, boy);
        alt.GetControlFromPosition(0, satir)!.Visible = true;
    }

    /// <summary>Formu okunur genişlikte tutar; geniş ekranda kutular ekran boyunca uzamaz.</summary>
    public static Panel EnFazla(Control c, int en, bool ortala = false)
    {
        var p = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        c.Dock = DockStyle.None;
        c.Location = Point.Empty;
        p.Controls.Add(c);
        p.SizeChanged += (_, _) =>
        {
            var genislik = Math.Min(en.Px(), p.ClientSize.Width);
            c.Bounds = new Rectangle(ortala ? (p.ClientSize.Width - genislik) / 2 : 0, 0, genislik, p.ClientSize.Height);
        };
        return p;
    }

    /// <summary>Kartları yukarıdan aşağıya dizen, sığmazsa kayan sütun.</summary>
    public static KartSutunu Sutun(params Kart[] kartlar) => new(kartlar);

    /// <summary>Solda ve sağda düğme/süzgeç bulunan araç satırı.</summary>
    /// <param name="kartDisi">Kartın içinde değil sayfanın üzerinde duruyorsa kartların görünen kenarıyla hizalanır.</param>
    public static Panel AracSatiri(Control[] solda, Control[]? sagda = null, bool kartDisi = false)
    {
        var p = new Panel { Dock = DockStyle.Fill, Height = 46.Px() };
        if (kartDisi) p.Padding = new Padding(Tema.KartPayi, 0, Tema.KartPayi, 0);
        // Son eklenen önce yerleşir: soldakiler ters, sağdakiler düz sırayla eklenir.
        foreach (var (parcalar, yon) in new[] { (solda.Reverse(), DockStyle.Left), ((sagda ?? []).AsEnumerable(), DockStyle.Right) })
            foreach (var c in parcalar)
            {
                p.Controls.Add(new Panel { Dock = yon, Width = 10.Px() });
                c.Dock = yon;
                p.Controls.Add(c);
            }
        return p;
    }
}
