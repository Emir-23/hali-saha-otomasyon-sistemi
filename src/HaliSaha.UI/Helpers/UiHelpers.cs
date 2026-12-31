using System.Runtime.CompilerServices;
using DevExpress.XtraEditors;
using HaliSaha.Business.Exceptions;

namespace HaliSaha.UI.Helpers;

public static class UiHelpers
{
    private static readonly Dictionary<string, SemaphoreSlim> Siralar = [];
    private static readonly AsyncLocal<string?> CalisanEkran = new();

    /// <summary>
    /// İşlemi çalıştırır, hataları kullanıcıya gösterir. Bir ekranın işlemleri sırayla yürür; çünkü aynı
    /// DbContext üzerinde iki sorgu birden çalışamaz. İşlemin içinden yapılan iç çağrı sıra beklemez.
    /// Yalnızca arayüz iş parçacığından çağrılır.
    /// </summary>
    public static async Task GuvenliCalistirAsync(Func<Task> action, Control? busyTarget = null,
        [CallerFilePath] string ekran = "")
    {
        SemaphoreSlim? sira = null;
        if (busyTarget is not null) busyTarget.Enabled = false;
        if (CalisanEkran.Value != ekran)
        {
            if (!Siralar.TryGetValue(ekran, out sira))
                Siralar[ekran] = sira = new SemaphoreSlim(1, 1);
            await sira.WaitAsync();
            CalisanEkran.Value = ekran;
        }

        try
        {
            Cursor.Current = Cursors.WaitCursor;
            await action();
        }
        catch (Exception ex)
        {
            HataGoster(ex);
        }
        finally
        {
            sira?.Release();
            Cursor.Current = Cursors.Default;
            if (busyTarget is not null) busyTarget.Enabled = true;
        }
    }

    private static void HataGoster(Exception ex)
    {
        if (ex is BusinessException)
            XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            XtraMessageBox.Show("Beklenmeyen bir hata oluştu.\n\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static bool Onayla(string soru, string baslik) =>
        XtraMessageBox.Show(soru, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
