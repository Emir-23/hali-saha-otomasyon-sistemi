using System.Security.Cryptography;
using System.Text;

namespace HaliSaha.Data.Security;

/// <summary>
/// Şifreleri tuzlu PBKDF2 ile saklar. Eski SHA-256 kayıtlarını da doğrular;
/// bu kayıtlar ilk başarılı girişte yeni biçime çevrilir.
/// </summary>
public static class SifreHasher
{
    private const string Onek = "PBKDF2";
    private const int Iterasyon = 210_000;
    private const int TuzBoyutu = 16;
    private const int AnahtarBoyutu = 32;

    public static string Hashle(string sifre)
    {
        var tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
        var anahtar = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Iterasyon, HashAlgorithmName.SHA512, AnahtarBoyutu);
        return $"{Onek}${Iterasyon}${Convert.ToBase64String(tuz)}${Convert.ToBase64String(anahtar)}";
    }

    public static bool Dogrula(string sifre, string? kayitli)
    {
        if (string.IsNullOrEmpty(sifre) || string.IsNullOrEmpty(kayitli)) return false;

        if (EskiBicimMi(kayitli))
        {
            var eski = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sifre)));
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(eski), Encoding.ASCII.GetBytes(kayitli.ToUpperInvariant()));
        }

        var parca = kayitli.Split('$');
        if (parca.Length != 4 || parca[0] != Onek || !int.TryParse(parca[1], out var iterasyon)) return false;
        var beklenen = Convert.FromBase64String(parca[3]);
        var hesaplanan = Rfc2898DeriveBytes.Pbkdf2(
            sifre, Convert.FromBase64String(parca[2]), iterasyon, HashAlgorithmName.SHA512, beklenen.Length);
        return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
    }

    public static bool EskiBicimMi(string kayitli) =>
        kayitli.Length == 64 && kayitli.All(char.IsAsciiHexDigit);
}
