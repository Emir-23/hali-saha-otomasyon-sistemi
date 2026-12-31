using HaliSaha.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data.Context;

public class HaliSahaDbContext : DbContext
{
    private const string AktifTelefon = "AktifTelefon";

    private readonly IIsletmeBaglami? _baglam;

    public HaliSahaDbContext(DbContextOptions<HaliSahaDbContext> options, IIsletmeBaglami? baglam = null) : base(options) =>
        _baglam = baglam;

    /// <summary>Doluysa bütün sorgular bu halı sahayla sınırlanır.</summary>
    public int? IsletmeId => _baglam?.IsletmeId;

    public DbSet<Isletme> Isletmeler => Set<Isletme>();
    public DbSet<IsletmeMusteri> IsletmeMusterileri => Set<IsletmeMusteri>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Saha> Sahalar => Set<Saha>();
    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Satis> Satislar => Set<Satis>();
    public DbSet<SatisDetay> SatisDetaylari => Set<SatisDetay>();
    public DbSet<Odeme> Odemeler => Set<Odeme>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>(e =>
        {
            e.HasIndex(x => x.KullaniciAdi).IsUnique();
            e.Property(x => x.KullaniciAdi).HasMaxLength(50).IsRequired();
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.Property(x => x.SifreHash).HasMaxLength(128).IsRequired();
            e.HasOne(x => x.Isletme).WithMany(x => x.Kullanicilar).HasForeignKey(x => x.IsletmeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Isletme>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Adres).HasMaxLength(200);
            e.Property(x => x.Telefon).HasMaxLength(20);
        });

        modelBuilder.Entity<IsletmeMusteri>(e =>
        {
            e.HasKey(x => new { x.IsletmeId, x.MusteriId });
            e.HasOne(x => x.Isletme).WithMany(x => x.Musteriler).HasForeignKey(x => x.IsletmeId);
            e.HasOne(x => x.Musteri).WithMany(x => x.Isletmeler).HasForeignKey(x => x.MusteriId);
        });

        modelBuilder.Entity<Saha>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.SaatlikUcret).HasPrecision(18, 2);
            e.HasOne(x => x.Isletme).WithMany(x => x.Sahalar).HasForeignKey(x => x.IsletmeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Musteri>(e =>
        {
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(20).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.TakimAdi).HasMaxLength(120);
            e.Property(x => x.SifreHash).HasMaxLength(128);

            // Aktif müşterinin sade 10 haneli numarası; silinen (pasif) müşteride NULL olur.
            // Böylece numara aktifler arasında benzersizdir, silinenin numarası yeniden kullanılabilir.
            e.Property<string?>(AktifTelefon).HasMaxLength(20).HasComputedColumnSql(
                "CASE WHEN `Aktif` THEN RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(`Telefon`, ' ', ''), '-', ''), '(', ''), ')', ''), 10) END",
                stored: true);
            e.HasIndex(AktifTelefon).IsUnique();
        });

        modelBuilder.Entity<Rezervasyon>(e =>
        {
            e.Property(x => x.Tutar).HasPrecision(18, 2);
            e.Ignore(x => x.EkstraKalan);
            e.Ignore(x => x.KalanTutar);
            e.HasOne(x => x.Saha).WithMany(x => x.Rezervasyonlar).HasForeignKey(x => x.SahaId);
            e.HasOne(x => x.Musteri).WithMany(x => x.Rezervasyonlar).HasForeignKey(x => x.MusteriId);
            e.HasOne(x => x.OlusturanKullanici).WithMany().HasForeignKey(x => x.OlusturanKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.SahaId, x.Tarih, x.BaslangicSaati });
        });

        modelBuilder.Entity<Urun>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Kategori).HasMaxLength(50);
            e.Property(x => x.BirimFiyat).HasPrecision(18, 2);
            e.HasOne(x => x.Isletme).WithMany().HasForeignKey(x => x.IsletmeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Satis>(e =>
        {
            e.Property(x => x.ToplamTutar).HasPrecision(18, 2);
            e.HasOne(x => x.Isletme).WithMany().HasForeignKey(x => x.IsletmeId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.KalanTutar);
            e.HasOne(x => x.Musteri).WithMany(x => x.Satislar).HasForeignKey(x => x.MusteriId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Rezervasyon).WithMany(x => x.Satislar).HasForeignKey(x => x.RezervasyonId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.SatisiYapanKullanici).WithMany().HasForeignKey(x => x.SatisiYapanKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SatisDetay>(e =>
        {
            e.Property(x => x.BirimFiyat).HasPrecision(18, 2);
            e.Ignore(x => x.AraToplam);
            e.HasOne(x => x.Satis).WithMany(x => x.Detaylar).HasForeignKey(x => x.SatisId);
            e.HasOne(x => x.Urun).WithMany(x => x.SatisDetaylari).HasForeignKey(x => x.UrunId);
        });

        modelBuilder.Entity<Odeme>(e =>
        {
            e.Property(x => x.Tutar).HasPrecision(18, 2);
            e.HasOne(x => x.Isletme).WithMany().HasForeignKey(x => x.IsletmeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.IsletmeId, x.OdemeTarihi });
            e.HasOne(x => x.Rezervasyon).WithMany(x => x.Odemeler).HasForeignKey(x => x.RezervasyonId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Satis).WithMany(x => x.Odemeler).HasForeignKey(x => x.SatisId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.AlanKullanici).WithMany().HasForeignKey(x => x.AlanKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        IsletmeSuzgeci(modelBuilder);
    }

    /// <summary>Halı saha sahibi hiçbir ekranda başka işletmenin kaydını göremez; sorgulara tek tek koşul yazmak gerekmez.</summary>
    private void IsletmeSuzgeci(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Saha>().HasQueryFilter(x => IsletmeId == null || x.IsletmeId == IsletmeId);
        modelBuilder.Entity<Urun>().HasQueryFilter(x => IsletmeId == null || x.IsletmeId == IsletmeId);
        modelBuilder.Entity<Satis>().HasQueryFilter(x => IsletmeId == null || x.IsletmeId == IsletmeId);
        modelBuilder.Entity<Odeme>().HasQueryFilter(x => IsletmeId == null || x.IsletmeId == IsletmeId);
        modelBuilder.Entity<IsletmeMusteri>().HasQueryFilter(x => IsletmeId == null || x.IsletmeId == IsletmeId);
        modelBuilder.Entity<Rezervasyon>().HasQueryFilter(x => IsletmeId == null || x.Saha.IsletmeId == IsletmeId);
        modelBuilder.Entity<SatisDetay>().HasQueryFilter(x => IsletmeId == null || x.Satis.IsletmeId == IsletmeId);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        IsletmeDenetle();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        IsletmeDenetle();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>Yeni kayda oturumun işletmesini yazar, başka işletmenin kaydının değiştirilmesini durdurur.</summary>
    private void IsletmeDenetle()
    {
        if (IsletmeId is not { } isletmeId) return;
        foreach (var kayit in ChangeTracker.Entries<IIsletmeKaydi>().Where(x => x.State is not (EntityState.Unchanged or EntityState.Detached)))
        {
            if (kayit.State == EntityState.Added && kayit.Entity is { IsletmeId: 0 }) kayit.Entity.IsletmeId = isletmeId;
            if (kayit.Entity.IsletmeId != isletmeId)
                throw new InvalidOperationException("Başka bir halı sahanın kaydı değiştirilemez.");
        }
    }
}
