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

    /// <param name="isletmeId">Halı saha sahibinin oturumu. null: süper admin veya müşteri.</param>
    public HaliSahaDbContext Yeni(int? isletmeId = 1, string veritabani = "halisaha_test") => new(new DbContextOptionsBuilder<HaliSahaDbContext>()
        .UseMySql(new MySqlConnectionStringBuilder(Baglanti) { Database = veritabani }.ConnectionString,
            new MySqlServerVersion(new Version(8, 0, 36)))
        .Options, new Baglam(isletmeId));

    private sealed record Baglam(int? IsletmeId) : IIsletmeBaglami;

    public async Task InitializeAsync()
    {
        await using var db = Yeni(isletmeId: null);
        await db.Database.EnsureDeletedAsync();
        await DbSeeder.SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await using var db = Yeni(isletmeId: null);
        await db.Database.EnsureDeletedAsync();
    }
}
