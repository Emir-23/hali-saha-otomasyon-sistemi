using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace HaliSaha.UI.Helpers;

/// <summary>Saat başlarını listeleyen açılır kutu ("09:00", "10:00" ...).</summary>
public class SaatKutusu : ComboBoxEdit
{
    private sealed record Secenek(TimeSpan Saat)
    {
        public override string ToString() => Metin.Saat(Saat);
    }

    public SaatKutusu()
    {
        Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        Properties.DropDownRows = 12;
    }

    public void Doldur(TimeSpan ilk, TimeSpan son)
    {
        var secili = Saat;
        Properties.Items.Clear();
        for (var s = ilk; s <= son; s += TimeSpan.FromHours(1)) Properties.Items.Add(new Secenek(s));
        Saat = secili;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public TimeSpan? Saat
    {
        get => (EditValue as Secenek)?.Saat;
        set => EditValue = value is { } s ? new Secenek(s) : null;
    }
}
