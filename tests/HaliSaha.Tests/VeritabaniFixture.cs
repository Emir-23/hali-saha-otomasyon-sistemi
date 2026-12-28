using System.Text.Json.Nodes;
using HaliSaha.Data.Context;
using HaliSaha.Data.Seed;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace HaliSaha.Tests;

/// <summary>
/// Testler gerçek MySQL/MariaDB üzerinde, ayrı "halisaha_test" veritabanında çalışır.
/// Bağlantı HALISAHA_TEST_DB ortam değişkeninden, yoksa UI projesinin (Git'e girmeyen)
/// appsettings.Development.json dosyasından alınır.
/// </summary>
public class VeritabaniFixture : IAsyncLifetime
{
    private static readonly string Baglanti = BaglantiOku();

    private static string BaglantiOku()
    {
        var baglanti = Environment.GetEnvironmentVariable("HALISAHA_TEST_DB");
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); baglanti is null && d is not null; d = d.Parent)
        {
            var ayar = Path.Combine(d.FullName, "src", "HaliSaha.UI", "appsettings.Development.json");
            if (File.Exists(ayar))
                baglanti = JsonNode.Parse(File.ReadAllText(ayar))?["ConnectionStrings"]?["Default"]?.GetValue<string>();
        }

        if (string.IsNullOrWhiteSpace(baglanti))
            throw new InvalidOperationException("Test bağlantısı yok: HALISAHA_TEST_DB tanımlayın.");
        return new MySqlConnectionStringBuilder(baglanti) { Database = "halisaha_test" }.ConnectionString;
    }

    public HaliSahaDbContext Yeni() => new(new DbContextOptionsBuilder<HaliSahaDbContext>()
        .UseMySql(Baglanti, new MySqlServerVersion(new Version(8, 0, 36)))
        .Options);

    public async Task InitializeAsync()
    {
        await using var db = Yeni();
        await db.Database.EnsureDeletedAsync();
        await DbSeeder.SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await using var db = Yeni();
        await db.Database.EnsureDeletedAsync();
    }
}
