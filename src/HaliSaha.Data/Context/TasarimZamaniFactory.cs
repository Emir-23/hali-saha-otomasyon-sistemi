using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HaliSaha.Data.Context;

/// <summary>Yalnızca "dotnet ef migrations add" komutu kullanır; veritabanına bağlanmaz.</summary>
public class TasarimZamaniFactory : IDesignTimeDbContextFactory<HaliSahaDbContext>
{
    public HaliSahaDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<HaliSahaDbContext>()
            .UseMySql("Server=localhost;Database=halisaha", new MySqlServerVersion(new Version(8, 0, 36)))
            .Options);
}
