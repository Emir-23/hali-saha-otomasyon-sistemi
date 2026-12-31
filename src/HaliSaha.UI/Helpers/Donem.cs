namespace HaliSaha.UI.Helpers;

public enum Donem { Bugun, Dun, BuHafta, BuAy, GecenAy }

public static class DonemUzantilari
{
    public static string Ad(this Donem donem) => donem switch
    {
        Donem.Bugun => "Bugün", Donem.Dun => "Dün", Donem.BuHafta => "Bu Hafta", Donem.BuAy => "Bu Ay",
        _ => "Geçen Ay"
    };

    public static (DateTime Bas, DateTime Bit) Aralik(this Donem donem)
    {
        var bugun = DateTime.Today;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        return donem switch
        {
            Donem.Bugun => (bugun, bugun),
            Donem.Dun => (bugun.AddDays(-1), bugun.AddDays(-1)),
            Donem.BuHafta => (bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7)), bugun),
            Donem.BuAy => (ayBasi, bugun),
            _ => (ayBasi.AddMonths(-1), ayBasi.AddDays(-1))
        };
    }

    public static IEnumerable<(string, Donem)> Secenekler(params Donem[] donemler) => donemler.Select(d => (d.Ad(), d));
}
