using HaliSaha.Business.Exceptions;
using HaliSaha.Data.Context;

namespace HaliSaha.Business.Services;

internal static class YetkiKurallari
{
    /// <summary>Halı saha sahibinin oturumunda süper admin işlemlerini durdurur.</summary>
    public static void SuperAdminGerekli(this HaliSahaDbContext db)
    {
        if (db.IsletmeId is not null) throw new BusinessException("Bu işlemi yalnızca süper admin yapabilir.");
    }
}
