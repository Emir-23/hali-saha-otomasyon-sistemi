using HaliSaha.Business;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Seed;
using HaliSaha.UI.Forms;
using HaliSaha.UI.Helpers;
using HaliSaha.UI.Theme;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize(); // Ekran ölçeği temadan önce belirlenmeli
        Tema.ConfigureApplication(SistemAyarlariStore.Yukle().Yogunluk == "Yoğun");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);

        var conn = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(conn))
        {
            DevExpress.XtraEditors.XtraMessageBox.Show(
                "Veritabanı bağlantı bilgisi tanımlı değil.\n\n" +
                "appsettings.example.json dosyasını appsettings.Development.json adıyla kopyalayıp " +
                "bağlantı bilgisini doldurun. Ayrıntı: README.md",
                "Yapılandırma Eksik",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        // Masaüstü simgesiyle açılınca MySQL'i ayrıca başlatmak gerekmesin.
        using var mysql = MySqlSunucu.GerekirseBaslat(conn);

        // XAMPP genelde MariaDB/MySQL 8.x; AutoDetect için sunucunun ayakta olması gerekir.
        var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
        // WinForms: tek scope uzun yaşar; Scoped DbContext eşzamanlı sorguda çakışır.
        services.AddDbContext<HaliSahaDbContext>(options =>
            options.UseMySql(conn, serverVersion), ServiceLifetime.Transient);

        services.AddSingleton<IIsletmeBaglami, OturumBaglami>();
        services.AddSingleton<IMusteriBaglami, OturumBaglami>();
        services.AddHaliSahaBusiness();
        services.AddTransient<LoginForm>();
        services.AddTransient<SuperAdminForm>();
        services.AddTransient<GenelDurumForm>();
        services.AddTransient<IsletmeForm>();
        services.AddTransient<MusteriHesaplariForm>();
        services.AddTransient<SistemAyarlariForm>();
        services.AddTransient<MainForm>();
        services.AddTransient<DashboardForm>();
        services.AddTransient<MusteriForm>();
        services.AddTransient<SahaForm>();
        services.AddTransient<UrunForm>();
        services.AddTransient<RezervasyonForm>();
        services.AddTransient<SatisForm>();
        services.AddTransient<KasaForm>();
        services.AddTransient<RaporForm>();
        services.AddTransient<SahipSohbetForm>();
        services.AddTransient<AyarlarForm>();
        services.AddTransient<MusteriShellForm>();
        services.AddTransient<MusteriAnaSayfaForm>();
        services.AddTransient<MusteriRezerveForm>();
        services.AddTransient<MusteriRezervasyonlarimForm>();
        services.AddTransient<MusteriSiparisForm>();
        services.AddTransient<MusteriSohbetForm>();
        services.AddTransient<MusteriProfilForm>();

        using var provider = services.BuildServiceProvider();

        try
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HaliSahaDbContext>();
            DbSeeder.SeedAsync(db).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            DevExpress.XtraEditors.XtraMessageBox.Show(
                "Veritabanına bağlanılamadı.\n\n" +
                "1) XAMPP MySQL'in çalıştığından emin olun\n" +
                "2) appsettings.json içindeki bağlantı bilgisini kontrol edin\n\n" +
                ex.Message,
                "Veritabanı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        // Çıkış yapılınca giriş ekranına dönülür; pencere kapatılırsa uygulama biter.
        while (true)
        {
            using var scope = provider.CreateScope();
            var login = scope.ServiceProvider.GetRequiredService<LoginForm>();
            if (login.ShowDialog() != DialogResult.OK)
                return;

            KabukForm pencere = Oturum.MusteriMi ? scope.ServiceProvider.GetRequiredService<MusteriShellForm>()
                : Oturum.SuperAdminMi ? scope.ServiceProvider.GetRequiredService<SuperAdminForm>()
                : scope.ServiceProvider.GetRequiredService<MainForm>();
            Application.Run(pencere);

            if (Oturum.GirisYapildi)
                return;
        }
    }
}
