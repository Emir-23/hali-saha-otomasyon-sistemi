using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using HaliSaha.Data.Entities;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;

namespace HaliSaha.UI.Controls;

/// <summary>Müşterinin halı saha seçtiği açılır liste. Seçim oturumda tutulur, bütün müşteri sayfalarında ortaktır.</summary>
public class HaliSahaKutusu : LookUpEdit
{
    private bool _dolduruluyor;

    public event Action? Secildi;

    public HaliSahaKutusu()
    {
        Properties.ValueMember = nameof(Isletme.Id);
        Properties.DisplayMember = nameof(Isletme.Ad);
        Properties.Columns.Add(new LookUpColumnInfo(nameof(Isletme.Ad), 230.Px(), "Halı saha"));
        Properties.Columns.Add(new LookUpColumnInfo(nameof(Isletme.Adres), 280.Px(), "Adres"));
        Properties.PopupWidth = 520.Px();
        Properties.ShowHeader = Properties.ShowFooter = false;
        Properties.NullText = "Halı saha seçin";
        EditValueChanged += (_, _) =>
        {
            if (_dolduruluyor) return;
            Oturum.MusteriIsletmeId = Secili?.Id;
            Secildi?.Invoke();
        };
    }

    public Isletme? Secili => (Properties.DataSource as List<Isletme>)?.FirstOrDefault(x => x.Id.Equals(EditValue));

    public void Doldur(List<Isletme> isletmeler)
    {
        _dolduruluyor = true;
        Properties.DataSource = isletmeler;
        Properties.DropDownRows = Math.Clamp(isletmeler.Count, 1, 10);
        EditValue = (isletmeler.FirstOrDefault(x => x.Id == Oturum.MusteriIsletmeId) ?? isletmeler.FirstOrDefault())?.Id;
        Oturum.MusteriIsletmeId = Secili?.Id;
        _dolduruluyor = false;
    }
}
