using HaliSaha.Business.Exceptions;
using HaliSaha.Business.Interfaces;
using HaliSaha.Data.Context;
using HaliSaha.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Business.Services;

public class SahaService : ISahaService
{
    private readonly HaliSahaDbContext _db;

    public SahaService(HaliSahaDbContext db) => _db = db;

    public Task<List<Saha>> ListeleAsync(bool sadeceAktif = true, int? isletmeId = null) =>
        _db.Sahalar
            .AsNoTracking()
            .Where(x => (!sadeceAktif || (x.Aktif && x.Isletme.Aktif)) && (isletmeId == null || x.IsletmeId == isletmeId))
            .OrderBy(x => x.Ad)
            .ToListAsync();

    public Task<Saha?> GetirAsync(int id) =>
        _db.Sahalar.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Saha> EkleAsync(Saha saha)
    {
        Validate(saha);
        _db.Sahalar.Add(saha);
        await _db.SaveChangesAsync();
        return saha;
    }

    public async Task GuncelleAsync(Saha saha)
    {
        try
        {
            Validate(saha);
        }
        catch (BusinessException)
        {
            _db.ChangeTracker.Clear(); // Reddedilen değişiklik sonraki kayıtta yazılmasın
            throw;
        }

        _db.Sahalar.Update(saha);
        await _db.SaveChangesAsync();
    }

    private static void Validate(Saha saha)
    {
        if (string.IsNullOrWhiteSpace(saha.Ad))
            throw new BusinessException("Saha adı zorunludur.");
        if (saha.SaatlikUcret <= 0)
            throw new BusinessException("Saatlik ücret 0'dan büyük olmalıdır.");
        if (saha.KapanisSaati <= saha.AcilisSaati)
            throw new BusinessException("Kapanış saati açılıştan sonra olmalıdır.");
    }
}
