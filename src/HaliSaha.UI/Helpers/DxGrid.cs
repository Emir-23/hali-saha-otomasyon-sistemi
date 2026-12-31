using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.UI.Controls;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Helpers;

public static class DxGrid
{
    /// <param name="bosMesaj">Tabloda kayıt yokken görünen yazı.</param>
    public static (GridControl Control, GridView View) Olustur(string bosMesaj, string bosSimge = Simge.Liste)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        Tema.StyleCardGrid(view);
        view.CustomDrawEmptyForeground += (_, e) =>
        {
            if (view.RowCount > 0) return;
            e.Cache.FillRectangle(Tema.SurfaceCard, e.Bounds);
            BosDurum.Ciz(e.Graphics, e.Bounds, bosSimge, bosMesaj, Tema.FontBody());
            e.Handled = true;
        };
        view.CustomDrawCell += HucreCiz;
        view.CustomDrawColumnHeader += BaslikCiz;
        view.RowClick += (_, _) => SecimGoster(view, true);
        grid.SizeChanged += (_, _) => Sigdir(grid, view);
        return (grid, view);
    }

    /// <summary>Tabloyu süzen arama kutusu.</summary>
    public static GirdiKutusu Arama(GridControl grid, string ipucu)
    {
        var kutu = new SearchControl { Client = grid };
        kutu.Properties.NullValuePrompt = ipucu;
        return UiChrome.Kutu(kutu, 290);
    }

    /// <param name="secimsiz">true: açılışta hiçbir satır seçili gelmez (satıra tıklayınca düzenlenen listeler).</param>
    /// <param name="darsaGizle">Tablo sığmadığında sırayla gizlenecek sütunlar.</param>
    public static void Bind(GridControl grid, object? data, bool secimsiz = false, params string[] darsaGizle)
    {
        grid.DataSource = null;
        grid.DataSource = data;
        if (grid.MainView is not GridView view) return;

        foreach (GridColumn kolon in view.Columns)
        {
            kolon.Caption = kolon.FieldName == "Durum" ? "   Durum" : Metin.Sutun(kolon.FieldName, kolon.GetCaption());
            if (kolon.FieldName == "Id") kolon.Visible = false;
            var tip = Nullable.GetUnderlyingType(kolon.ColumnType) ?? kolon.ColumnType;
            if (tip == typeof(decimal))
            {
                kolon.DisplayFormat.FormatType = FormatType.Custom;
                kolon.DisplayFormat.FormatString = "#,##0.## ₺";
            }
            if (tip == typeof(decimal) || tip == typeof(int))
            {
                kolon.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
                kolon.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
            }
        }
        view.OptionsView.ColumnAutoWidth = false;
        foreach (GridColumn kolon in view.Columns) kolon.MinWidth = 20; // Önceki yüklemenin alt sınırı genişliği büyütmesin
        view.BestFitColumns();
        foreach (GridColumn kolon in view.Columns)
            if (SimgeliMi(kolon.FieldName)) kolon.Width += 56.Px(); // Baştaki işaretin yeri
            else if (kolon.FieldName is "Saat" or "Zaman") kolon.Width += 12.Px();
        if (view.Columns["Durum"] is { } durum) durum.Width = Math.Max(durum.Width + 24.Px(), 140.Px());
        // Saat, tutar ve durum dar pencerede kesilmesin; daralan sütunlar yazı sütunları olsun.
        foreach (GridColumn kolon in view.Columns)
            if (kolon.FieldName is "Saat" or "Zaman" or "Durum" || kolon.AppearanceCell.TextOptions.HAlignment == HorzAlignment.Far)
                kolon.MinWidth = kolon.Width;
        foreach (GridColumn kolon in view.Columns) kolon.Tag = kolon.Width;
        grid.Tag = darsaGizle;
        view.OptionsView.ColumnAutoWidth = true;
        Sigdir(grid, view);
        SecimGoster(view, !secimsiz);
    }

    /// <summary>Dar pencerede az önemli sütunları gizler, yer açılınca geri getirir.</summary>
    private static void Sigdir(GridControl grid, GridView view)
    {
        if (grid.Tag is not string[] { Length: > 0 } adaylar || view.Columns.Count == 0) return;
        var gizli = new HashSet<string> { "Id" };
        int Toplam() => view.Columns.Cast<GridColumn>().Where(k => !gizli.Contains(k.FieldName)).Sum(k => k.Tag as int? ?? k.Width);
        foreach (var aday in adaylar)
            if (Toplam() > grid.ClientSize.Width) gizli.Add(aday);

        view.BeginUpdate();
        var sira = 0;
        foreach (GridColumn kolon in view.Columns)
            kolon.VisibleIndex = gizli.Contains(kolon.FieldName) ? -1 : sira++;
        view.EndUpdate();
    }

    /// <summary>Seçili satırın renkli görünüp görünmeyeceği. Satıra tıklanınca kendiliğinden açılır.</summary>
    public static void SecimGoster(GridView view, bool goster)
    {
        view.OptionsSelection.EnableAppearanceFocusedRow = goster;
        view.OptionsSelection.EnableAppearanceHideSelection = goster;
    }

    public static int? SeciliId(GridView view) =>
        view.FocusedRowHandle < 0 ? null : view.GetRowCellValue(view.FocusedRowHandle, "Id") as int?;

    /// <summary>Tablonun bütün satırlarıyla birlikte kapladığı yükseklik.</summary>
    public static int Boy(GridView view) => view.DataRowCount == 0 ? 210.Px()
        : view.ColumnPanelRowHeight + view.DataRowCount * (view.RowHeight + 1) + 6.Px();

    /// <summary>Tablolu kartı satır sayısı kadar yükseltir.</summary>
    public static SiganAlan Sigan(Kart kart, GridControl grid)
    {
        var view = (GridView)grid.MainView;
        kart.Controls.Add(grid);
        var alan = new SiganAlan(kart, () => Boy(view));
        grid.DataSourceChanged += (_, _) => alan.Yenile();
        view.RowCountChanged += (_, _) => alan.Yenile(); // Arama ve süzme
        return alan;
    }

    /// <summary>Başlık satırını çizgisiz ve soluk yazıyla çizer; sıralama yönü okla görünür.</summary>
    private static void BaslikCiz(object sender, ColumnHeaderCustomDrawEventArgs e)
    {
        e.Cache.FillRectangle(Tema.SurfaceCard, e.Bounds);
        e.Cache.FillRectangle(Tema.Cizgi, new Rectangle(e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Width, 1));
        if (e.Column is { } kolon)
        {
            var ok = kolon.SortOrder == ColumnSortOrder.Ascending ? "  ▲" : kolon.SortOrder == ColumnSortOrder.Descending ? "  ▼" : "";
            using var bicim = new StringFormat(StringFormatFlags.NoWrap)
            {
                LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter,
                Alignment = kolon.AppearanceHeader.TextOptions.HAlignment == HorzAlignment.Far ? StringAlignment.Far : StringAlignment.Near
            };
            e.Cache.DrawString(kolon.GetCaption() + ok, Tema.FontLabel(10f), e.Cache.GetSolidBrush(Tema.OnCardMuted),
                Rectangle.Inflate(e.Bounds, -6.Px(), 0), bicim);
        }
        e.Handled = true;
    }

    private static bool SimgeliMi(string alan) => alan is "Musteri" or "Urun" or "Saha" or "HaliSaha" or "Kaynak";

    /// <summary>Durum rozetini ve ad sütunlarının başındaki işareti (baş harf, ürün, saha simgesi) çizer.</summary>
    private static void HucreCiz(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.CellValue is not string metin) return;
        var simgeli = SimgeliMi(e.Column.FieldName);
        if (!simgeli && e.Column.FieldName != "Durum") return;
        e.Appearance.FillRectangle(e.Cache, e.Bounds);
        e.Handled = true;
        if (metin == "") return;
        if (simgeli)
        {
            SimgeliHucre((GridView)sender, e, metin);
            return;
        }

        var yazi = Tema.FontKalin(9f);
        var en = Math.Min(e.Bounds.Width - 16.Px(), TextRenderer.MeasureText(metin, yazi).Width + 16.Px());
        var boy = 28.Px();
        using var resim = new Bitmap(en + 1, boy + 1);
        using (var g = Graphics.FromImage(resim))
        {
            g.Clear(e.Appearance.BackColor);
            Rozet.Ciz(g, new Rectangle(0, 0, en, boy), metin, yazi, Metin.DurumRengi(metin));
        }
        e.Cache.DrawImage(resim, new Point(e.Bounds.X + 12.Px(), e.Bounds.Y + (e.Bounds.Height - boy) / 2));
    }

    private static void SimgeliHucre(GridView view, RowCellCustomDrawEventArgs e, string metin)
    {
        var boy = Math.Min(36.Px(), e.Bounds.Height - 6.Px());
        if (e.Bounds.Width < 120.Px()) boy = 0; // Dar sütunda simge yerine adın tamamı görünür
        else using (var resim = new Bitmap(boy, boy))
        {
            using (var g = Graphics.FromImage(resim))
            {
                g.Clear(e.Appearance.BackColor);
                var alan = new Rectangle(0, 0, boy - 1, boy - 1);
                if (e.Column.FieldName == "Musteri") Simge.Avatar(g, metin, alan);
                else
                {
                    var kategori = e.Column.FieldName == "Urun" && view.Columns["Kategori"] is { } k ? view.GetRowCellValue(e.RowHandle, k) as string : null;
                    var (zemin, renk) = Simge.KategoriRengi(kategori);
                    Simge.Kutucuk(g, SimgeSec(e, metin, kategori), alan, zemin, renk);
                }
            }
            e.Cache.DrawImage(resim, new Point(e.Bounds.X + 4.Px(), e.Bounds.Y + (e.Bounds.Height - boy) / 2));
        }
        using var bicim = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        e.Cache.DrawString(metin, Tema.FontKalin(10.5f), e.Cache.GetSolidBrush(Tema.OnCard),
            new Rectangle(e.Bounds.X + boy + 12.Px(), e.Bounds.Y, e.Bounds.Width - boy - 12.Px(), e.Bounds.Height), bicim);
    }

    private static string SimgeSec(RowCellCustomDrawEventArgs e, string metin, string? kategori) => e.Column.FieldName switch
    {
        "Saha" or "HaliSaha" => Simge.Saha,
        "Kaynak" => metin.StartsWith("Rezervasyon") ? Simge.Takvim : metin == "Ürün satışı" ? Simge.Sepet : Simge.Kasa,
        _ => Simge.Kategori(kategori)
    };
}
