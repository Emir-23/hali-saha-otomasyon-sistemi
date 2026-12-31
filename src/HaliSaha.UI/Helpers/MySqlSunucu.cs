using System.Diagnostics;
using System.Net.NetworkInformation;
using DevExpress.XtraSplashScreen;
using MySqlConnector;

namespace HaliSaha.UI.Helpers;

/// <summary>
/// XAMPP'taki MySQL kapalıysa açar. Sunucuyu bu program açtıysa çıkışta düzgünce kapatır;
/// XAMPP panelinden açılmış bir sunucuya dokunmaz.
/// </summary>
internal sealed class MySqlSunucu : IDisposable
{
    private const string XamppKlasoru = @"C:\xampp\mysql";
    private static readonly TimeSpan BeklemeSuresi = TimeSpan.FromSeconds(30);

    private readonly string _baglanti;

    private MySqlSunucu(string baglanti) => _baglanti = baglanti;

    /// <summary>Sunucu zaten açıksa veya XAMPP bulunamazsa null döner; bağlantı hatasını çağıran gösterir.</summary>
    public static MySqlSunucu? GerekirseBaslat(string baglanti)
    {
        try
        {
            var ayar = new MySqlConnectionStringBuilder(baglanti) { Database = "", Pooling = false };
            var port = (int)ayar.Port;
            var program = Path.Combine(XamppKlasoru, "bin", "mysqld.exe");

            if (ayar.Server is not ("127.0.0.1" or "localhost") || PortAcik(port) || !File.Exists(program))
                return null;

            SplashScreenManager.ShowDefaultWaitForm("Halı Saha açılıyor", "Veritabanı başlatılıyor...");
            try
            {
                // Çıktılar yönlendirilmezse mysqld kendi konsolunu kapatırken günlük dosyasını da kapatıyor
                // ve sonraki günlük satırlarını açık olan bir tablo dosyasına yazıyor. Değiştirmeyin.
                using var surec = Process.Start(new ProcessStartInfo(program)
                {
                    Arguments = $"--defaults-file=\"{XamppKlasoru}\\bin\\my.ini\" --standalone --port={port}",
                    WorkingDirectory = XamppKlasoru,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });

                var sure = Stopwatch.StartNew();
                while (!PortAcik(port) && surec is { HasExited: false } && sure.Elapsed < BeklemeSuresi)
                    Thread.Sleep(200);
            }
            finally
            {
                SplashScreenManager.CloseDefaultWaitForm();
            }

            return new MySqlSunucu(ayar.ConnectionString);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"MySQL başlatılamadı: {ex.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        try
        {
            MySqlConnection.ClearAllPools();
            using var baglanti = new MySqlConnection(_baglanti);
            baglanti.Open();

            // Programın ikinci penceresi veya başka bir araç bağlıysa sunucu açık kalır.
            using var komut = baglanti.CreateCommand();
            komut.CommandText =
                "SELECT COUNT(*) FROM information_schema.PROCESSLIST " +
                "WHERE USER <> 'system user' AND ID <> CONNECTION_ID()";
            if (Convert.ToInt32(komut.ExecuteScalar()) > 0)
                return;

            komut.CommandText = "SHUTDOWN";
            komut.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"MySQL kapatılamadı: {ex.Message}");
        }
    }

    private static bool PortAcik(int port) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(u => u.Port == port);
}
