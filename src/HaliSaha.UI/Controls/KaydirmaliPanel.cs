using DevExpress.XtraEditors;

namespace HaliSaha.UI.Controls;

/// <summary>Sığmayınca kayan panel. Kaydırma çubuğu temaya uyar, zemini üzerinde durduğu kartın rengini alır.</summary>
public class KaydirmaliPanel : XtraScrollableControl
{
    public KaydirmaliPanel()
    {
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        AutoScroll = true;
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        RengiAl();
    }

    protected override void OnParentBackColorChanged(EventArgs e)
    {
        base.OnParentBackColorChanged(e);
        RengiAl();
    }

    private void RengiAl()
    {
        if (Parent is null) return;
        Appearance.BackColor = Parent.BackColor;
        Appearance.Options.UseBackColor = true;
    }
}
