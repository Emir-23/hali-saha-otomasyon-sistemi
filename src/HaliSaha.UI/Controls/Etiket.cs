using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace HaliSaha.UI.Controls;

/// <summary>
/// DevExpress LabelControl üzerine kurulu ortak etiket. Saydam zeminlidir ve "&amp;" karakterini olduğu gibi gösterir.
/// </summary>
public class Etiket : LabelControl
{
    public Etiket()
    {
        AutoSizeMode = LabelAutoSizeMode.None;
        UseMnemonic = false;
        Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        Appearance.TextOptions.VAlignment = VertAlignment.Top;
        Appearance.Options.UseTextOptions = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ContentAlignment TextAlign
    {
        set
        {
            var ad = value.ToString();
            Appearance.TextOptions.HAlignment = ad.EndsWith("Right") ? HorzAlignment.Far
                : ad.EndsWith("Center") ? HorzAlignment.Center : HorzAlignment.Near;
            Appearance.TextOptions.VAlignment = ad.StartsWith("Bottom") ? VertAlignment.Bottom
                : ad.StartsWith("Middle") ? VertAlignment.Center : VertAlignment.Top;
        }
    }
}
