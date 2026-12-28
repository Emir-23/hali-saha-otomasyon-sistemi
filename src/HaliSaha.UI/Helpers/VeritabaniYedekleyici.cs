using System.Diagnostics;
using HaliSaha.Business.Exceptions;
using MySqlConnector;

namespace HaliSaha.UI.Helpers;

/// <summary>mysqldump ile veritabanının tam SQL yedeğini alır.</summary>
public static class VeritabaniYedekleyici
{
    private const string VarsayilanYol = @"C:\xampp\mysql\bin\mysqldump.exe";

    public static async Task<string> YedekAlAsync(string baglanti, string? mysqldumpYolu, string? klasor = null)
    {
        var exe = string.IsNullOrWhiteSpace(mysqldumpYolu) ? VarsayilanYol : mysqldumpYolu;
        if (!File.Exists(exe))
            throw new BusinessException($"mysqldump bulunamadı: {exe}\nYolu ayar dosyasında Yedek:MysqldumpYolu ile belirtin.");

        klasor ??= Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "HaliSaha Yedekleri");
        Directory.CreateDirectory(klasor);
        var hedef = Path.Combine(klasor, $"halisaha-{DateTime.Now:yyyyMMdd-HHmmss}.sql");

        var b = new MySqlConnectionStringBuilder(baglanti);
        var bilgi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        };
        foreach (var arg in new[]
                 {
                     $"--host={b.Server}", $"--port={b.Port}", $"--user={b.UserID}",
                     "--single-transaction", "--routines", "--default-character-set=utf8mb4",
                     $"--result-file={hedef}", b.Database
                 })
            bilgi.ArgumentList.Add(arg);
        // Şifre komut satırında görünmesin diye ortam değişkeniyle verilir.
        if (!string.IsNullOrEmpty(b.Password))
            bilgi.Environment["MYSQL_PWD"] = b.Password;

        using var islem = Process.Start(bilgi) ?? throw new BusinessException("mysqldump başlatılamadı.");
        var hata = await islem.StandardError.ReadToEndAsync();
        await islem.WaitForExitAsync();
        if (islem.ExitCode != 0)
        {
            File.Delete(hedef);
            throw new BusinessException($"Yedek alınamadı: {hata.Trim()}");
        }

        return hedef;
    }
}
