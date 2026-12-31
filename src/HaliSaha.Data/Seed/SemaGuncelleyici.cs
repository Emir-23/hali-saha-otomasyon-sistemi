using HaliSaha.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using MySqlConnector;

namespace HaliSaha.Data.Seed;

/// <summary>Veritabanı şemasını EF Core migration'larıyla günceller.</summary>
public static class SemaGuncelleyici
{
    public static async Task GuncelleAsync(HaliSahaDbContext db)
    {
        var olusturucu = db.GetService<IRelationalDatabaseCreator>();
        if (await olusturucu.ExistsAsync() && await olusturucu.HasTablesAsync())
        {
            if (!await db.GetService<IHistoryRepository>().ExistsAsync())
                await EskiVeritabaniniDevralAsync(db);
            if ((await db.Database.GetPendingMigrationsAsync()).Any())
                await YinelenenTelefonKontrolAsync(db);
        }

        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Migration'dan önce kurulmuş veritabanında tablolar zaten vardır. Eksik kolonlar eklenir ve
    /// ilk migration uygulanmış sayılır; kayıtlara dokunulmaz.
    /// </summary>
    private static async Task EskiVeritabaniniDevralAsync(HaliSahaDbContext db)
    {
        await KolonEkleAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `TakimAdi` varchar(120) NULL");
        await KolonEkleAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `SifreHash` varchar(128) NULL");
        await KolonEkleAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `SmsHatirlatma` tinyint(1) NOT NULL DEFAULT 1");
        await KolonEkleAsync(db, "ALTER TABLE `Musteriler` ADD COLUMN `BosSahaBildirim` tinyint(1) NOT NULL DEFAULT 1");

        var gecmis = db.GetService<IHistoryRepository>();
        var ilk = db.Database.GetMigrations().First();
        await db.Database.ExecuteSqlRawAsync(gecmis.GetCreateIfNotExistsScript());
        await db.Database.ExecuteSqlRawAsync(gecmis.GetInsertScript(new HistoryRow(ilk, ProductInfo.GetVersion())));
    }

    private static async Task KolonEkleAsync(HaliSahaDbContext db, string sql)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync(sql);
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateFieldName)
        {
            // Kolon zaten var.
        }
    }

    /// <summary>Benzersiz indeks yinelenen numarada kurulamaz; yarım kalmasın diye önceden denetlenir.</summary>
    private static async Task YinelenenTelefonKontrolAsync(HaliSahaDbContext db)
    {
        var telefonlar = await db.Musteriler.Where(x => x.Aktif).Select(x => x.Telefon).ToListAsync();
        var yinelenen = telefonlar
            .GroupBy(x => { var r = string.Concat(x.Where(char.IsDigit)); return r.Length > 10 ? r[^10..] : r; })
            .Where(g => g.Count() > 1)
            .Select(g => g.First())
            .ToList();
        if (yinelenen.Count > 0)
            throw new InvalidOperationException(
                "Aynı telefon birden fazla aktif müşteride kayıtlı: " + string.Join(", ", yinelenen) +
                ". Fazla kayıtların numarasını düzeltip uygulamayı yeniden açın.");
    }
}
